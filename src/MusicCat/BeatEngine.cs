using System.Diagnostics;
using System.Runtime.InteropServices;
using NAudio.Wave;

namespace MusicCat;

/// <summary>
/// 用 WASAPI 回环抓系统正在播放的声音，算一条平滑电平 + 一条低频包络，
/// 再从低频里做自适应阈值的节拍检测。没有音频设备时静默失败，由界面退回呼吸动画。
/// </summary>
public sealed class BeatEngine : IDisposable
{
    private readonly object _gate = new();

    private WasapiLoopbackCapture? _capture;
    private WaveFormat? _fmt;

    private float _level;
    private float _bass;
    private float _pulse;
    private float _baseline = 0.012f;
    private double _sensitivity = 1.0;

    private float _lp;              // 一阶低通状态
    private long _lastBeatMs;
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    private volatile bool _running;
    private bool _disposed;

    public bool Running => _running;

    /// <summary>采集启动 / 停止时触发，true 表示真的抓到了音频设备。</summary>
    public event Action<bool>? StateChanged;

    public float Level { get { lock (_gate) return _level; } }
    public float Bass { get { lock (_gate) return _bass; } }
    public float Pulse { get { lock (_gate) return _pulse; } }

    public void SetSensitivity(double value)
    {
        lock (_gate) _sensitivity = Math.Clamp(value, 0.4, 2.5);
    }

    public void Start()
    {
        if (_disposed || _running) return;

        try
        {
            var capture = new WasapiLoopbackCapture();
            capture.DataAvailable += OnData;
            capture.RecordingStopped += OnStopped;
            capture.StartRecording();

            _capture = capture;
            _fmt = capture.WaveFormat;
            _running = true;
            StateChanged?.Invoke(true);
        }
        catch
        {
            _capture = null;
            _fmt = null;
            _running = false;
            StateChanged?.Invoke(false);
        }
    }

    public void Stop()
    {
        if (!_running && _capture == null) return;

        WasapiLoopbackCapture? capture = _capture;
        _capture = null;
        _fmt = null;
        _running = false;

        if (capture != null)
        {
            try
            {
                capture.DataAvailable -= OnData;
                capture.RecordingStopped -= OnStopped;
                capture.StopRecording();
                capture.Dispose();
            }
            catch
            {
            }
        }

        lock (_gate)
        {
            _level = 0;
            _bass = 0;
            _pulse = 0;
        }
        StateChanged?.Invoke(false);
    }

    private void OnStopped(object? sender, StoppedEventArgs e)
    {
        // 设备被拔掉 / 被独占时 WASAPI 会自己停，这里只把状态收干净，不重试。
        _running = false;
        StateChanged?.Invoke(false);
    }

    private void OnData(object? sender, WaveInEventArgs e)
    {
        if (e.BytesRecorded <= 0) return;

        WaveFormat? fmt = _fmt;
        if (fmt == null) return;

        try
        {
            int channels = Math.Max(1, fmt.Channels);
            bool isFloat = fmt.Encoding == WaveFormatEncoding.IeeeFloat && fmt.BitsPerSample == 32;
            bool isShort = fmt.BitsPerSample == 16;

            if (!isFloat && !isShort) return;

            Span<byte> buffer = e.Buffer.AsSpan(0, e.BytesRecorded);
            int stride = Math.Max(1, channels * 2);   // 每两个声道周期取一次，降采样

            double sum = 0;
            int count = 0;
            float lowSum = 0;
            int lowCount = 0;
            const float cutoff = 0.078f;

            if (isFloat)
            {
                Span<float> samples = MemoryMarshal.Cast<byte, float>(buffer);
                for (int i = 0; i < samples.Length; i += stride)
                {
                    float v = samples[i];
                    sum += (double)v * v;
                    count++;

                    _lp += cutoff * (v - _lp);
                    lowSum += _lp * _lp;
                    lowCount++;
                }
            }
            else
            {
                for (int i = 0; i + 1 < buffer.Length; i += 2 * stride)
                {
                    float v = (short)(buffer[i] | (buffer[i + 1] << 8)) / 32768f;
                    sum += (double)v * v;
                    count++;

                    _lp += cutoff * (v - _lp);
                    lowSum += _lp * _lp;
                    lowCount++;
                }
            }

            if (count == 0) return;

            // 音乐 RMS 一般在 0.03–0.25，乘 4 后落在可视区间。
            float visual = Math.Clamp((float)Math.Sqrt(sum / count) * 4f, 0f, 1f);

            // 低频包络：降采样后约 150Hz 的一阶低通，底鼓会把它顶起来。
            float bass = lowCount > 0
                ? Math.Clamp((float)Math.Sqrt(lowSum / lowCount) * 9f, 0f, 1f)
                : 0f;

            long now = _clock.ElapsedMilliseconds;

            lock (_gate)
            {
                _level += (visual - _level) * 0.35f;
                _bass += (bass - _bass) * 0.45f;

                // 阈值随当前段落自动升降：安静段落不会被噪声误触，高潮段也不会一直糊着。
                float trigger = Math.Max(0.012f, _baseline * (float)(1.42 / _sensitivity));
                if (_bass > trigger && now - _lastBeatMs > 190)
                {
                    _lastBeatMs = now;
                    _pulse = Math.Max(_pulse, Math.Clamp(0.55f + _bass * 0.7f, 0.55f, 1f));
                }

                _baseline += (_bass - _baseline) * 0.02f;
                if (_baseline < 0.004f) _baseline = 0.004f;
            }
        }
        catch
        {
            // 单块数据异常不该中断整条采集链路。
        }
    }

    /// <summary>界面每帧调用：让节拍脉冲自然回落，约 380ms 衰减到接近 0。</summary>
    public void Advance(double seconds)
    {
        lock (_gate)
        {
            if (_pulse <= 0.001f)
            {
                _pulse = 0;
                return;
            }
            _pulse -= (float)(seconds * 2.6);
            if (_pulse < 0) _pulse = 0;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
    }
}
