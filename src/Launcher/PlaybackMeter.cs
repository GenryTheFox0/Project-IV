using NAudio.CoreAudioApi;
using System.Runtime.InteropServices;

namespace ProjectVI;

// Read the output meter for this launcher's processes. No samples or microphones are opened.
internal sealed class PlaybackMeter : IDisposable
{
    private readonly MMDeviceEnumerator _devices = new();
    private readonly List<MMDevice> _endpoints = [];
    private readonly List<AudioSessionControl> _sessions = [];

    public void Refresh(HashSet<uint> processIds)
    {
        Clear();
        foreach (var endpoint in _devices.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            _endpoints.Add(endpoint);
            var group = endpoint.AudioSessionManager.Sessions;
            for (int i = 0; i < group.Count; i++)
            {
                var session = group[i];
                if (processIds.Contains(session.GetProcessID)) _sessions.Add(session);
                else session.Dispose();
            }
        }
    }
    public float Peak()
    {
        float peak = 0;
        foreach (var session in _sessions)
        {
            try { peak = Math.Max(peak, session.AudioMeterInformation.MasterPeakValue); }
            catch (COMException) { }
        }
        return peak;
    }
    private void Clear()
    {
        foreach (var session in _sessions) session.Dispose();
        _sessions.Clear();
        foreach (var endpoint in _endpoints) endpoint.Dispose();
        _endpoints.Clear();
    }
    public void Dispose() { Clear(); _devices.Dispose(); }
}
