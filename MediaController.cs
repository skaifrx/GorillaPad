using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace GorillaPad
{
    /// <summary>
    /// Live Windows Media Session integration (GlobalSystemMediaTransportControlsSessionManager).
    /// Extracts the currently playing track's Title (Müzik Adı), Album (Albüm), Artist (Sanatçı),
    /// PlaybackStatus (Playing / Paused), and actual Album Cover Thumbnail using pure WinRT reflection
    /// with Windows.Storage.Streams.DataReader:
    /// 1. IRandomAccessStreamReference thumbRef = mediaProperties.Thumbnail
    /// 2. thumbRef.OpenReadAsync() -> wait -> GetResults() -> IRandomAccessStreamWithContentType stream
    /// 3. uint size = (uint)stream.Size
    /// 4. var inputStream = stream.GetInputStreamAt(0) -> Activator.CreateInstance(dataReaderType, inputStream)
    /// 5. dataReader.LoadAsync(size) -> wait -> byte[] bytes = new byte[size] -> dataReader.ReadBytes(bytes)
    /// 6. Loads bytes into Texture2D on the Unity main thread and samples its dominant vibrant color for the ambient glow.
    /// </summary>
    public class MediaController : MonoBehaviour
    {
        public static MediaController Instance { get; private set; }

        private const byte VK_MEDIA_NEXT_TRACK = 0xB0;
        private const byte VK_MEDIA_PREV_TRACK = 0xB1;
        private const byte VK_MEDIA_PLAY_PAUSE = 0xB3;
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        private static readonly Color FallbackNeutralGlow = new Color(0.75f, 0.78f, 0.88f, 0.48f);
        private static readonly Color MonochromeWarmSilverGlow = new Color(0.92f, 0.94f, 0.98f, 0.72f);

        public string CurrentTitle { get; private set; } = "Waiting for Media...";
        public string CurrentAlbum { get; private set; } = "Album";
        public string CurrentArtist { get; private set; } = "Artist";
        public bool IsPlaying { get; private set; } = false;

        public Sprite CurrentCoverSprite { get; private set; }
        public Color TargetAmbientGlowColor { get; private set; } = FallbackNeutralGlow;
        public Color SmoothedAmbientGlowColor { get; private set; } = FallbackNeutralGlow;

        public event Action OnMediaStateChanged;

        private Sprite _fallbackMusicNoteSprite;
        private Texture2D _dynamicCoverTexture;
        private Sprite _dynamicCoverSprite;

        private readonly object _syncLock = new object();
        private bool _hasPendingUpdate;
        private string _pendingTitle = "Waiting for Media...";
        private string _pendingAlbum = "Album";
        private string _pendingArtist = "Artist";
        private bool _pendingIsPlaying;
        private byte[] _pendingCoverBytes;
        private bool _pendingCoverIsSameAsPrevious;
        private bool _pendingHasNoSession;

        private volatile bool _workerRunning;
        private CancellationTokenSource _workerCts;
        private Task _workerTask;
        private Process _persistentWorkerProcess;

        // In-process WinRT reflection cache
        private bool _checkedInProcessWinRT;
        private bool _inProcessWinRTSupported;
        private Type _tSessionManager;
        private Type _tIAsyncInfo;
        private Type _tIRandomAccessStreamRef;
        private Type _tIRandomAccessStream;
        private Type _tDataReader;
        private string _inProcessLastTrackKey = string.Empty;
        private string _lastUploadedTrackKey = string.Empty;

        private void Awake()
        {
            Instance = this;
            _fallbackMusicNoteSprite = CreateMinimalMusicNoteFallbackSprite(256);
            CurrentCoverSprite = _fallbackMusicNoteSprite;
            TargetAmbientGlowColor = FallbackNeutralGlow;
            SmoothedAmbientGlowColor = FallbackNeutralGlow;
        }

        private void Update()
        {
            if (!ConfigManager.MediaControlEnabled)
            {
                StopPersistentWorkerIfRunning();
                return;
            }

            EnsurePersistentWorkerRunning();

            // Smoothly cross-fade the radial ambient backlight glow color only while menu is open and color hasn't settled
            if (MenuManager.Instance != null && MenuManager.Instance.IsOpen)
            {
                Color current = SmoothedAmbientGlowColor;
                Color target = TargetAmbientGlowColor;
                if (Mathf.Abs(current.r - target.r) > 0.002f ||
                    Mathf.Abs(current.g - target.g) > 0.002f ||
                    Mathf.Abs(current.b - target.b) > 0.002f ||
                    Mathf.Abs(current.a - target.a) > 0.002f)
                {
                    float dt = Time.unscaledDeltaTime;
                    float lerpT = 1f - Mathf.Exp(-6.5f * dt);
                    SmoothedAmbientGlowColor = Color.Lerp(current, target, lerpT);
                }
                else
                {
                    SmoothedAmbientGlowColor = target;
                }
            }

            bool applyNow = false;
            bool noSession = false;
            string nextTitle = null;
            string nextAlbum = null;
            string nextArtist = null;
            bool nextPlaying = false;
            byte[] nextCover = null;
            bool coverSame = false;

            lock (_syncLock)
            {
                if (_hasPendingUpdate)
                {
                    _hasPendingUpdate = false;
                    applyNow = true;
                    noSession = _pendingHasNoSession;
                    nextTitle = _pendingTitle;
                    nextAlbum = _pendingAlbum;
                    nextArtist = _pendingArtist;
                    nextPlaying = _pendingIsPlaying;
                    nextCover = _pendingCoverBytes;
                    coverSame = _pendingCoverIsSameAsPrevious;
                    _pendingCoverBytes = null;
                }
            }

            if (applyNow)
            {
                ApplyMediaSnapshotOnMainThread(noSession, nextTitle, nextAlbum, nextArtist, nextPlaying, nextCover, coverSame);
            }
        }

        public void ForceRefreshNow()
        {
            if (ConfigManager.MediaControlEnabled)
            {
                EnsurePersistentWorkerRunning();
            }
        }

        public void PreviousTrack()
        {
            SendMediaVirtualKey(VK_MEDIA_PREV_TRACK);
        }

        public void TogglePlayPause()
        {
            SendMediaVirtualKey(VK_MEDIA_PLAY_PAUSE);
            IsPlaying = !IsPlaying;
            OnMediaStateChanged?.Invoke();
        }

        public void NextTrack()
        {
            SendMediaVirtualKey(VK_MEDIA_NEXT_TRACK);
        }

        private static void SendMediaVirtualKey(byte vk)
        {
            try
            {
                keybd_event(vk, 0, KEYEVENTF_EXTENDEDKEY, UIntPtr.Zero);
                keybd_event(vk, 0, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[GorillaPad] Media key dispatch warning: {ex.Message}");
            }
        }

        private void EnsurePersistentWorkerRunning()
        {
            if (_workerRunning && _workerTask != null && !_workerTask.IsCompleted) return;
            _workerRunning = true;

            _workerCts?.Cancel();
            _workerCts?.Dispose();
            _workerCts = new CancellationTokenSource();
            CancellationToken token = _workerCts.Token;

            _workerTask = Task.Run(() => PersistentWinRTMediaLoop(token), token);
        }

        private void StopPersistentWorkerIfRunning()
        {
            if (!_workerRunning && _workerCts == null && _persistentWorkerProcess == null)
                return;

            _workerRunning = false;
            try { _workerCts?.Cancel(); } catch { }
            try
            {
                if (_persistentWorkerProcess != null && !_persistentWorkerProcess.HasExited)
                {
                    _persistentWorkerProcess.Kill();
                }
            }
            catch { }
            _persistentWorkerProcess = null;
        }

        /// <summary>
        /// Pure WinRT reflection helper using Windows.Storage.Streams.DataReader:
        /// 1. thumbRef.OpenReadAsync() -> wait -> GetResults() -> IRandomAccessStreamWithContentType stream
        /// 2. uint size = (uint)stream.Size
        /// 3. var inputStream = stream.GetInputStreamAt(0)
        /// 4. Activator.CreateInstance(dataReaderType, inputStream)
        /// 5. dataReader.LoadAsync(size) -> wait -> byte[] bytes = new byte[size] -> dataReader.ReadBytes(bytes)
        /// </summary>
        private byte[] ExtractThumbnailBytesViaWinRTReflection(object thumbRef)
        {
            if (thumbRef == null || _tIRandomAccessStreamRef == null || _tIRandomAccessStream == null || _tDataReader == null)
                return null;

            object stream = null;
            object reader = null;
            try
            {
                MethodInfo openReadMethod = _tIRandomAccessStreamRef.GetMethod("OpenReadAsync");
                if (openReadMethod == null) return null;

                object asyncOp = openReadMethod.Invoke(thumbRef, null);
                stream = WaitWinRTAsyncOpAndGetResults(asyncOp);
                if (stream == null) return null;

                PropertyInfo sizeProp = _tIRandomAccessStream.GetProperty("Size");
                if (sizeProp == null) return null;

                ulong rawSize = Convert.ToUInt64(sizeProp.GetValue(stream));
                if (rawSize == 0 || rawSize > 8388608UL) return null;
                uint size = (uint)rawSize;

                MethodInfo getInputStreamMethod = _tIRandomAccessStream.GetMethod("GetInputStreamAt");
                if (getInputStreamMethod == null) return null;

                object inputStream = getInputStreamMethod.Invoke(stream, new object[] { 0UL });
                if (inputStream == null) return null;

                reader = Activator.CreateInstance(_tDataReader, new object[] { inputStream });
                if (reader == null) return null;

                MethodInfo loadAsyncMethod = _tDataReader.GetMethod("LoadAsync", new[] { typeof(uint) });
                if (loadAsyncMethod == null) return null;

                object loadOp = loadAsyncMethod.Invoke(reader, new object[] { size });
                object loadedObj = WaitWinRTAsyncOpAndGetResults(loadOp);
                uint loaded = loadedObj != null ? Convert.ToUInt32(loadedObj) : size;
                if (loaded == 0) return null;

                byte[] bytes = new byte[loaded];
                MethodInfo readBytesMethod = _tDataReader.GetMethod("ReadBytes", new[] { typeof(byte[]) });
                if (readBytesMethod == null) return null;

                readBytesMethod.Invoke(reader, new object[] { bytes });
                return bytes;
            }
            catch
            {
                return null;
            }
            finally
            {
                DisposeWinRTObject(reader);
                DisposeWinRTObject(stream);
            }
        }

        private object WaitWinRTAsyncOpAndGetResults(object asyncOp)
        {
            if (asyncOp == null) return null;

            PropertyInfo statusProp = _tIAsyncInfo?.GetProperty("Status") ?? asyncOp.GetType().GetProperty("Status");
            int spins = 0;
            while (spins < 150)
            {
                if (statusProp != null)
                {
                    int status = Convert.ToInt32(statusProp.GetValue(asyncOp));
                    if (status != 0) break; // 0 = Started, 1 = Completed, 2 = Canceled, 3 = Error
                }
                Thread.Sleep(10);
                spins++;
            }

            MethodInfo getResults = asyncOp.GetType().GetMethod("GetResults");
            return getResults?.Invoke(asyncOp, null);
        }

        private static void DisposeWinRTObject(object obj)
        {
            if (obj == null) return;
            try
            {
                if (obj is IDisposable disp)
                {
                    disp.Dispose();
                    return;
                }
                typeof(IDisposable).GetMethod("Dispose")?.Invoke(obj, null);
            }
            catch { }
        }

        private bool TryPollWinRTInProcess()
        {
            try
            {
                if (!_checkedInProcessWinRT)
                {
                    _checkedInProcessWinRT = true;
                    _tSessionManager = Type.GetType("Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager, Windows.Media, ContentType=WindowsRuntime", false);
                    _tIAsyncInfo = Type.GetType("Windows.Foundation.IAsyncInfo, Windows.Foundation, ContentType=WindowsRuntime", false);
                    _tIRandomAccessStreamRef = Type.GetType("Windows.Storage.Streams.IRandomAccessStreamReference, Windows.Storage.Streams, ContentType=WindowsRuntime", false);
                    _tIRandomAccessStream = Type.GetType("Windows.Storage.Streams.IRandomAccessStream, Windows.Storage.Streams, ContentType=WindowsRuntime", false);
                    _tDataReader = Type.GetType("Windows.Storage.Streams.DataReader, Windows.Storage.Streams, ContentType=WindowsRuntime", false);

                    _inProcessWinRTSupported = _tSessionManager != null &&
                                               _tIRandomAccessStreamRef != null &&
                                               _tIRandomAccessStream != null &&
                                               _tDataReader != null;
                }

                if (!_inProcessWinRTSupported)
                    return false;

                MethodInfo reqAsync = _tSessionManager.GetMethod("RequestAsync", BindingFlags.Public | BindingFlags.Static);
                if (reqAsync == null) return false;

                object mgr = WaitWinRTAsyncOpAndGetResults(reqAsync.Invoke(null, null));
                if (mgr == null) return false;

                object session = mgr.GetType().GetMethod("GetCurrentSession")?.Invoke(mgr, null);
                if (session == null)
                {
                    _inProcessLastTrackKey = string.Empty;
                    lock (_syncLock)
                    {
                        _pendingHasNoSession = true;
                        _pendingTitle = "Waiting for Media...";
                        _pendingAlbum = "Album";
                        _pendingArtist = "Artist";
                        _pendingIsPlaying = false;
                        _pendingCoverBytes = null;
                        _pendingCoverIsSameAsPrevious = false;
                        _hasPendingUpdate = true;
                    }
                    return true;
                }

                object playbackInfo = session.GetType().GetMethod("GetPlaybackInfo")?.Invoke(session, null);
                object playbackStatusObj = playbackInfo?.GetType().GetProperty("PlaybackStatus")?.GetValue(playbackInfo);
                bool isPlaying = playbackStatusObj != null && Convert.ToInt32(playbackStatusObj) == 4; // 4 = Playing

                object propsOp = session.GetType().GetMethod("TryGetMediaPropertiesAsync")?.Invoke(session, null);
                object props = WaitWinRTAsyncOpAndGetResults(propsOp);
                if (props == null) return false;

                string title = (props.GetType().GetProperty("Title")?.GetValue(props) as string)?.Trim();
                string album = (props.GetType().GetProperty("AlbumTitle")?.GetValue(props) as string)?.Trim();
                string artist = (props.GetType().GetProperty("Artist")?.GetValue(props) as string)?.Trim();

                if (string.IsNullOrWhiteSpace(title)) title = "Waiting for Media...";
                if (string.IsNullOrWhiteSpace(artist)) artist = "Artist";
                if (string.IsNullOrWhiteSpace(album)) album = artist != "Artist" ? artist : "Album";

                string trackKey = $"{title}|{artist}";
                byte[] coverBytes = null;
                bool coverSame = false;

                if (string.Equals(trackKey, _inProcessLastTrackKey, StringComparison.Ordinal))
                {
                    coverSame = true;
                }
                else
                {
                    _inProcessLastTrackKey = trackKey;
                    object thumbRef = props.GetType().GetProperty("Thumbnail")?.GetValue(props);
                    if (thumbRef != null)
                    {
                        coverBytes = ExtractThumbnailBytesViaWinRTReflection(thumbRef);
                    }
                }

                lock (_syncLock)
                {
                    _pendingHasNoSession = false;
                    _pendingTitle = title;
                    _pendingAlbum = album;
                    _pendingArtist = artist;
                    _pendingIsPlaying = isPlaying;
                    _pendingCoverBytes = coverBytes;
                    _pendingCoverIsSameAsPrevious = coverSame;
                    _hasPendingUpdate = true;
                }

                return true;
            }
            catch
            {
                _inProcessWinRTSupported = false;
                return false;
            }
        }

        /// <summary>
        /// Persistent background WinRT worker using pure WinRT reflection with Windows.Storage.Streams.DataReader:
        /// 1. $openReadOp = $tIRef.GetMethod('OpenReadAsync').Invoke($thumbRef, $null)
        /// 2. $stream = Await $openReadOp $tStreamWithCT
        /// 3. $size = [uint32]($tIRandom.GetProperty('Size').GetValue($stream))
        /// 4. $inputStream = $tIRandom.GetMethod('GetInputStreamAt').Invoke($stream, @([uint64]0))
        /// 5. $reader = [System.Activator]::CreateInstance($tDataReader, @($inputStream))
        /// 6. $loaded = Await ($reader.LoadAsync($size)) ([uint32])
        /// 7. $bytes = New-Object byte[] $loaded; $reader.ReadBytes($bytes)
        /// </summary>
        private async Task PersistentWinRTMediaLoop(CancellationToken token)
        {
            while (_workerRunning && ConfigManager.MediaControlEnabled && !token.IsCancellationRequested)
            {
                if (TryPollWinRTInProcess())
                {
                    try { await Task.Delay(1750, token).ConfigureAwait(false); }
                    catch { return; }
                    continue;
                }
                break;
            }

            const string psScript = @"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Stop'
try {
    Add-Type -AssemblyName System.Runtime.WindowsRuntime
    $tMgr = [Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager, Windows.Media, ContentType = WindowsRuntime]
    $tProps = [Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties, Windows.Media, ContentType = WindowsRuntime]
    $tStatus = [Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus, Windows.Media, ContentType = WindowsRuntime]
    $tIRef = [Windows.Storage.Streams.IRandomAccessStreamReference, Windows.Storage.Streams, ContentType = WindowsRuntime]
    $tStreamWithCT = [Windows.Storage.Streams.IRandomAccessStreamWithContentType, Windows.Storage.Streams, ContentType = WindowsRuntime]
    $tIRandom = [Windows.Storage.Streams.IRandomAccessStream, Windows.Storage.Streams, ContentType = WindowsRuntime]
    $tIInput = [Windows.Storage.Streams.IInputStream, Windows.Storage.Streams, ContentType = WindowsRuntime]
    $tDataReader = [Windows.Storage.Streams.DataReader, Windows.Storage.Streams, ContentType = WindowsRuntime]

    $openReadMethod = $tIRef.GetMethod('OpenReadAsync')
    $sizeProp = $tIRandom.GetProperty('Size')
    $getInputStreamMethod = $tIRandom.GetMethod('GetInputStreamAt')
    $disposeMethod = [System.IDisposable].GetMethod('Dispose')

    $asTaskGeneric = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
        $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'
    })[0]

    function Await($WinRtTask, $ResultType) {
        $asTask = $asTaskGeneric.MakeGenericMethod($ResultType)
        $netTask = $asTask.Invoke($null, @($WinRtTask))
        $netTask.Wait(1500) | Out-Null
        return $netTask.Result
    }

    function ToB64([string]$s) {
        if ([string]::IsNullOrEmpty($s)) { return '' }
        return [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes($s))
    }

    $mgr = Await ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager]::RequestAsync()) ($tMgr)
    $lastCoverKey = ''
    $lastHadCover = $false

    while ($true) {
        try {
            $session = $mgr.GetCurrentSession()
            if ($null -eq $session) {
                $allSessions = $mgr.GetSessions()
                if ($null -ne $allSessions -and $allSessions.Count -gt 0) {
                    $session = $allSessions[0]
                }
            }

            if ($null -eq $session) {
                Write-Output 'NONE'
                $lastCoverKey = ''
                $lastHadCover = $false
            } else {
                $info = $session.GetPlaybackInfo()
                $isPlaying = ($null -ne $info -and $info.PlaybackStatus -eq [Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus]::Playing)
                $statusStr = if ($isPlaying) { 'PLAYING' } else { 'PAUSED' }

                $props = Await ($session.TryGetMediaPropertiesAsync()) ($tProps)
                $title = if ([string]::IsNullOrWhiteSpace($props.Title)) { 'Waiting for Media...' } else { $props.Title.Trim() }
                $album = if ([string]::IsNullOrWhiteSpace($props.AlbumTitle)) { '' } else { $props.AlbumTitle.Trim() }
                $artist = if ([string]::IsNullOrWhiteSpace($props.Artist)) { 'Artist' } else { $props.Artist.Trim() }
                if ([string]::IsNullOrWhiteSpace($album)) {
                    $album = if ($artist -ne 'Artist') { $artist } else { 'Album' }
                }

                $trackKey = ""$title|$artist""
                $coverToken = 'EMPTY'

                if ($trackKey -eq $lastCoverKey) {
                    $coverToken = 'SAME'
                } elseif ($null -ne $props.Thumbnail) {
                    $lastCoverKey = $trackKey
                    $stream = $null
                    $reader = $null
                    try {
                        $thumbRef = $props.Thumbnail
                        $openOp = $openReadMethod.Invoke($thumbRef, $null)
                        $stream = Await $openOp $tStreamWithCT
                        if ($null -ne $stream) {
                            $rawSize = [uint64]($sizeProp.GetValue($stream))
                            if ($rawSize -gt 0 -and $rawSize -lt 8388608) {
                                $size = [uint32]$rawSize
                                $inputStream = $getInputStreamMethod.Invoke($stream, @([uint64]0))
                                $reader = [System.Activator]::CreateInstance($tDataReader, @($inputStream))
                                $loaded = Await ($reader.LoadAsync($size)) ([uint32])
                                if ($loaded -gt 32) {
                                    $bytes = New-Object byte[] $loaded
                                    $reader.ReadBytes($bytes)
                                    $coverToken = [Convert]::ToBase64String($bytes)
                                }
                            }
                        }
                    } catch {
                        $coverToken = 'EMPTY'
                    } finally {
                        if ($null -ne $reader) { try { $reader.Dispose() } catch {} }
                        if ($null -ne $stream) { try { $disposeMethod.Invoke($stream, $null) } catch {} }
                    }
                } else {
                    $lastCoverKey = $trackKey
                }

                $tB64 = ToB64 $title
                $alB64 = ToB64 $album
                $arB64 = ToB64 $artist
                Write-Output ""OK|$statusStr|$tB64|$alB64|$arB64|$coverToken""
            }
        } catch {
            Write-Output 'NONE'
        }
        Start-Sleep -Milliseconds 1750
    }
} catch {
    Write-Output 'FATAL'
}";

            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(psScript));

            while (_workerRunning && ConfigManager.MediaControlEnabled && !token.IsCancellationRequested)
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand {encoded}",
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.UTF8
                    };

                    using (Process proc = Process.Start(psi))
                    {
                        _persistentWorkerProcess = proc;
                        if (proc == null)
                        {
                            Thread.Sleep(2000);
                            continue;
                        }

                        while (_workerRunning && !proc.HasExited)
                        {
                            string line = proc.StandardOutput.ReadLine();
                            if (line == null) break;
                            ParseWorkerOutputLine(line.Trim());
                        }
                    }
                }
                catch
                {
                }
                finally
                {
                    _persistentWorkerProcess = null;
                }

                if (_workerRunning)
                {
                    Thread.Sleep(1500);
                }
            }

            _workerRunning = false;
        }

        private void ParseWorkerOutputLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return;

            if (line == "NONE" || line == "FATAL")
            {
                lock (_syncLock)
                {
                    _pendingHasNoSession = true;
                    _pendingTitle = "Waiting for Media...";
                    _pendingAlbum = "Album";
                    _pendingArtist = "Artist";
                    _pendingIsPlaying = false;
                    _pendingCoverBytes = null;
                    _pendingCoverIsSameAsPrevious = false;
                    _hasPendingUpdate = true;
                }
                return;
            }

            if (!line.StartsWith("OK|", StringComparison.Ordinal))
                return;

            string[] parts = line.Split('|');
            if (parts.Length < 6)
                return;

            bool isPlaying = string.Equals(parts[1], "PLAYING", StringComparison.OrdinalIgnoreCase);
            string title = DecodeUtf8Base64OrDefault(parts[2], "Waiting for Media...");
            string album = DecodeUtf8Base64OrDefault(parts[3], "Album");
            string artist = DecodeUtf8Base64OrDefault(parts[4], "Artist");
            string coverToken = parts[5];

            bool coverSame = string.Equals(coverToken, "SAME", StringComparison.Ordinal);
            byte[] coverBytes = null;

            if (!coverSame && !string.Equals(coverToken, "EMPTY", StringComparison.Ordinal) && coverToken.Length > 32)
            {
                try
                {
                    coverBytes = Convert.FromBase64String(coverToken);
                }
                catch
                {
                    coverBytes = null;
                }
            }

            lock (_syncLock)
            {
                _pendingHasNoSession = false;
                _pendingTitle = title;
                _pendingAlbum = album;
                _pendingArtist = artist;
                _pendingIsPlaying = isPlaying;
                _pendingCoverBytes = coverBytes;
                _pendingCoverIsSameAsPrevious = coverSame;
                _hasPendingUpdate = true;
            }
        }

        private static string DecodeUtf8Base64OrDefault(string b64, string fallback)
        {
            if (string.IsNullOrWhiteSpace(b64))
                return fallback;

            try
            {
                byte[] bytes = Convert.FromBase64String(b64);
                string decoded = Encoding.UTF8.GetString(bytes).Trim();
                return string.IsNullOrWhiteSpace(decoded) ? fallback : decoded;
            }
            catch
            {
                return fallback;
            }
        }

        private void ApplyMediaSnapshotOnMainThread(
            bool noSession,
            string title,
            string album,
            string artist,
            bool isPlaying,
            byte[] coverBytes,
            bool coverSameAsPrevious)
        {
            bool changed = CurrentTitle != title ||
                           CurrentAlbum != album ||
                           CurrentArtist != artist ||
                           IsPlaying != isPlaying;

            CurrentTitle = title;
            CurrentAlbum = album;
            CurrentArtist = artist;
            IsPlaying = isPlaying;

            if (noSession)
            {
                _lastUploadedTrackKey = string.Empty;
                if (CurrentCoverSprite != _fallbackMusicNoteSprite)
                {
                    CurrentCoverSprite = _fallbackMusicNoteSprite;
                    TargetAmbientGlowColor = FallbackNeutralGlow;
                    changed = true;
                }
            }
            else if (!coverSameAsPrevious)
            {
                string trackKey = $"{title}|{artist}";
                if (!string.Equals(trackKey, _lastUploadedTrackKey, StringComparison.Ordinal))
                {
                    _lastUploadedTrackKey = trackKey;
                    if (coverBytes != null && coverBytes.Length > 32)
                    {
                        if (_dynamicCoverTexture == null)
                        {
                            _dynamicCoverTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                            {
                                filterMode = FilterMode.Bilinear,
                                wrapMode = TextureWrapMode.Clamp
                            };
                        }

                        if (ImageConversion.LoadImage(_dynamicCoverTexture, coverBytes))
                        {
                            _dynamicCoverTexture.filterMode = FilterMode.Bilinear;
                            _dynamicCoverTexture.wrapMode = TextureWrapMode.Clamp;

                            if (_dynamicCoverSprite != null)
                            {
                                Destroy(_dynamicCoverSprite);
                            }

                            _dynamicCoverSprite = Sprite.Create(
                                _dynamicCoverTexture,
                                new Rect(0, 0, _dynamicCoverTexture.width, _dynamicCoverTexture.height),
                                new Vector2(0.5f, 0.5f),
                                100f);

                            CurrentCoverSprite = _dynamicCoverSprite;
                            TargetAmbientGlowColor = ExtractDominantVibrantColor(_dynamicCoverTexture);
                            changed = true;
                        }
                        else
                        {
                            CurrentCoverSprite = _fallbackMusicNoteSprite;
                            TargetAmbientGlowColor = FallbackNeutralGlow;
                            changed = true;
                        }
                    }
                    else
                    {
                        CurrentCoverSprite = _fallbackMusicNoteSprite;
                        TargetAmbientGlowColor = FallbackNeutralGlow;
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                OnMediaStateChanged?.Invoke();
            }
        }

        public static Color ExtractDominantVibrantColor(Texture2D tex)
        {
            if (tex == null)
                return FallbackNeutralGlow;

            try
            {
                int w = tex.width;
                int h = tex.height;
                int stepX = Mathf.Max(1, w / 22);
                int stepY = Mathf.Max(1, h / 22);

                float weightedR = 0f;
                float weightedG = 0f;
                float weightedB = 0f;
                float totalWeight = 0f;
                int validPixelCount = 0;

                for (int y = stepY / 2; y < h; y += stepY)
                {
                    for (int x = stepX / 2; x < w; x += stepX)
                    {
                        Color c = tex.GetPixel(x, y);
                        if (c.a < 0.25f) continue;

                        Color.RGBToHSV(c, out _, out float s, out float v);
                        // Filter out near-black pixels so dark album backgrounds don't muddy the aura
                        if (v < 0.14f) continue;

                        validPixelCount++;
                        float weight = (0.18f + s * 2.40f) * (0.25f + v * 1.05f);
                        weightedR += c.r * weight;
                        weightedG += c.g * weight;
                        weightedB += c.b * weight;
                        totalWeight += weight;
                    }
                }

                if (totalWeight > 0.001f && validPixelCount > 0)
                {
                    Color avg = new Color(weightedR / totalWeight, weightedG / totalWeight, weightedB / totalWeight, 1f);
                    Color.RGBToHSV(avg, out float hOut, out float sOut, out float vOut);

                    // If the cover is monochrome / black-and-white (low saturation), emit a clean soft warm-white/silver glow at alpha = 0.55f
                    if (sOut <= 0.12f)
                    {
                        return MonochromeWarmSilverGlow;
                    }

                    // Boost color visibility via HSV: ensure V >= 0.78f and clamp S >= 0.58f for bright ambient glow
                    float boostedS = Mathf.Clamp(Mathf.Max(sOut * 1.35f, 0.58f), 0.58f, 0.98f);
                    float boostedV = Mathf.Clamp(Mathf.Max(vOut * 1.32f, 0.78f), 0.78f, 1.00f);
                    Color boosted = Color.HSVToRGB(hOut, boostedS, boostedV);
                    boosted.a = 0.86f;
                    return boosted;
                }

                // If the cover art is almost purely black/monochrome, still emit the visible warm-white/silver glow
                return MonochromeWarmSilverGlow;
            }
            catch { }

            return MonochromeWarmSilverGlow;
        }

        private static Sprite CreateMinimalMusicNoteFallbackSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color bgDark = new Color(0.075f, 0.082f, 0.102f, 1f); // #13151A
            Color noteColor = new Color(0.36f, 0.39f, 0.45f, 0.95f);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);

                    float headL = Vector2.Distance(new Vector2((p.x - 0.36f) * 0.88f, p.y - 0.34f), Vector2.zero) - 0.068f;
                    float headR = Vector2.Distance(new Vector2((p.x - 0.60f) * 0.88f, p.y - 0.38f), Vector2.zero) - 0.068f;
                    float stemL = SdfSegment(p, new Vector2(0.415f, 0.35f), new Vector2(0.415f, 0.66f)) - 0.018f;
                    float stemR = SdfSegment(p, new Vector2(0.655f, 0.39f), new Vector2(0.655f, 0.70f)) - 0.018f;
                    float beam = SdfSegment(p, new Vector2(0.415f, 0.65f), new Vector2(0.655f, 0.69f)) - 0.028f;

                    float d = Mathf.Min(Mathf.Min(headL, headR), Mathf.Min(Mathf.Min(stemL, stemR), beam));
                    float a = Mathf.Clamp01(0.5f - d * size * 0.75f);

                    pixels[y * size + x] = Color.Lerp(bgDark, noteColor, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float SdfSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private void OnDestroy()
        {
            StopPersistentWorkerIfRunning();
        }
    }
}
