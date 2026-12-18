using System.Diagnostics;
using System.Windows;
using Windows.Media.Control;

namespace MusicCat;

/// <summary>
/// 系统媒体会话（SMTC）的薄封装：读当前播放器的曲目、播放状态与进度，并转发控制命令。
/// 任何一步失败都只是返回 false，绝不把异常抛到 UI 线程。
/// </summary>
public sealed class MusicSession : IDisposable
{
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;

    private readonly object _gate = new();

    private string _title = "";
    private string _artist = "";
    private string _app = "";
    private bool _playing;
    private TimeSpan _position;
    private TimeSpan _duration;
    private TimeSpan _lastPosition;
    private readonly Stopwatch _sinceTimeline = Stopwatch.StartNew();
    private bool _disposed;

    /// <summary>曲目 / 播放状态 / 进度任一变化都会触发，回调已切回 UI 线程。</summary>
    public event Action? Changed;

    /// <summary>切歌或换播放器时触发，用于让小猫伸爪并重载歌词。</summary>
    public event Action? TrackChanged;

    public bool Available { get; private set; }

    public string Title { get { lock (_gate) return _title; } }
    public string Artist { get { lock (_gate) return _artist; } }
    public string SourceApp { get { lock (_gate) return _app; } }
    public bool IsPlaying { get { lock (_gate) return _playing; } }
    public TimeSpan Duration { get { lock (_gate) return _duration; } }

    /// <summary>播放中按本地时钟插值，避免两次时间线事件之间进度条卡住不动。</summary>
    public TimeSpan Position
    {
        get
        {
            lock (_gate)
            {
                if (!_playing) return _position;
                TimeSpan pos = _lastPosition + _sinceTimeline.Elapsed;
                if (_duration > TimeSpan.Zero && pos > _duration) pos = _duration;
                return pos < TimeSpan.Zero ? TimeSpan.Zero : pos;
            }
        }
    }

    public double Progress
    {
        get
        {
            TimeSpan total = Duration;
            if (total <= TimeSpan.Zero) return 0;
            double ratio = Position.TotalSeconds / total.TotalSeconds;
            return double.IsFinite(ratio) ? Math.Clamp(ratio, 0, 1) : 0;
        }
    }

    public async Task StartAsync()
    {
        try
        {
            _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _manager.CurrentSessionChanged += OnManagerSessionChanged;
            Available = true;
            Bind(_manager.GetCurrentSession());
            await RefreshAsync(raiseTrackChanged: true);
        }
        catch
        {
            Available = false;
            RaiseChanged();
        }
    }

    private void OnManagerSessionChanged(GlobalSystemMediaTransportControlsSessionManager sender, CurrentSessionChangedEventArgs args)
    {
        try
        {
            Bind(sender.GetCurrentSession());
            _ = RefreshAsync(raiseTrackChanged: true);
        }
        catch
        {
        }
    }

    private void Bind(GlobalSystemMediaTransportControlsSession? session)
    {
        if (ReferenceEquals(_session, session)) return;

        if (_session != null)
        {
            try
            {
                _session.MediaPropertiesChanged -= OnMediaPropertiesChanged;
                _session.PlaybackInfoChanged -= OnPlaybackInfoChanged;
                _session.TimelinePropertiesChanged -= OnTimelineChanged;
            }
            catch
            {
            }
        }

        _session = session;

        if (_session != null)
        {
            try
            {
                _session.MediaPropertiesChanged += OnMediaPropertiesChanged;
                _session.PlaybackInfoChanged += OnPlaybackInfoChanged;
                _session.TimelinePropertiesChanged += OnTimelineChanged;
            }
            catch
            {
            }
        }
    }

    private void OnMediaPropertiesChanged(GlobalSystemMediaTransportControlsSession sender, MediaPropertiesChangedEventArgs args)
        => _ = RefreshAsync(raiseTrackChanged: true);

    private void OnPlaybackInfoChanged(GlobalSystemMediaTransportControlsSession sender, PlaybackInfoChangedEventArgs args)
        => _ = RefreshAsync(raiseTrackChanged: false);

    private void OnTimelineChanged(GlobalSystemMediaTransportControlsSession sender, TimelinePropertiesChangedEventArgs args)
    {
        try
        {
            var timeline = sender.GetTimelineProperties();
            lock (_gate)
            {
                _position = timeline.Position;
                _lastPosition = timeline.Position;
                _duration = timeline.EndTime > TimeSpan.Zero ? timeline.EndTime - timeline.StartTime : timeline.EndTime;
                if (_duration <= TimeSpan.Zero) _duration = timeline.EndTime;
                _sinceTimeline.Restart();
            }
            RaiseChanged();
        }
        catch
        {
        }
    }

    private async Task RefreshAsync(bool raiseTrackChanged)
    {
        GlobalSystemMediaTransportControlsSession? session = _session;
        if (session == null)
        {
            bool hadTrack;
            lock (_gate)
            {
                hadTrack = _title.Length > 0;
                _title = "";
                _artist = "";
                _app = "";
                _playing = false;
                _position = TimeSpan.Zero;
                _lastPosition = TimeSpan.Zero;
                _duration = TimeSpan.Zero;
            }
            if (hadTrack) RaiseTrackChanged();
            RaiseChanged();
            return;
        }

        string previousTitle;
        lock (_gate) previousTitle = _title;

        try
        {
            var props = await session.TryGetMediaPropertiesAsync();
            var info = session.GetPlaybackInfo();
            var timeline = session.GetTimelineProperties();

            string title = props?.Title ?? "";
            string artist = props?.Artist ?? "";
            bool playing = info?.PlaybackStatus ==
                GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

            lock (_gate)
            {
                _title = title;
                _artist = artist;
                _app = session.SourceAppUserModelId ?? "";
                _playing = playing;
                _position = timeline.Position;
                _lastPosition = timeline.Position;
                _duration = timeline.EndTime > TimeSpan.Zero ? timeline.EndTime - timeline.StartTime : timeline.EndTime;
                if (_duration <= TimeSpan.Zero) _duration = timeline.EndTime;
                _sinceTimeline.Restart();
            }

            if (raiseTrackChanged && !string.Equals(previousTitle, title, StringComparison.Ordinal))
                RaiseTrackChanged();
            RaiseChanged();
        }
        catch
        {
        }
    }

    // ---------- 控制 ----------

    public async Task<bool> TogglePlayPauseAsync()
    {
        try
        {
            return _session != null && await _session.TryTogglePlayPauseAsync();
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> NextAsync()
    {
        try
        {
            return _session != null && await _session.TrySkipNextAsync();
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> PreviousAsync()
    {
        try
        {
            return _session != null && await _session.TrySkipPreviousAsync();
        }
        catch
        {
            return false;
        }
    }

    /// <summary>拖动进度条后跳转，单位是曲目内的相对位置。</summary>
    public async Task<bool> SeekAsync(TimeSpan position)
    {
        try
        {
            if (_session == null) return false;
            if (position < TimeSpan.Zero) position = TimeSpan.Zero;
            bool ok = await _session.TryChangePlaybackPositionAsync(position.Ticks);
            if (ok)
            {
                lock (_gate)
                {
                    _position = position;
                    _lastPosition = position;
                    _sinceTimeline.Restart();
                }
            }
            return ok;
        }
        catch
        {
            return false;
        }
    }

    private void RaiseChanged()
    {
        Dispatch(() => Changed?.Invoke());
    }

    private void RaiseTrackChanged()
    {
        Dispatch(() => TrackChanged?.Invoke());
    }

    private static void Dispatch(Action action)
    {
        Application? app = Application.Current;
        if (app == null) return;
        try
        {
            if (app.Dispatcher.CheckAccess()) action();
            else app.Dispatcher.BeginInvoke(action);
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        try
        {
            if (_manager != null) _manager.CurrentSessionChanged -= OnManagerSessionChanged;
            Bind(null);
        }
        catch
        {
        }

        _manager = null;
        _session = null;
    }
}
