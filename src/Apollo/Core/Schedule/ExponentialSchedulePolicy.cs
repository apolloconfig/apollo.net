namespace Com.Ctrip.Framework.Apollo.Core.Schedule;

internal class ExponentialSchedulePolicy(int delayTimeLowerBound, int delayTimeUpperBound) : ISchedulePolicy
{
    private int _lastDelayTime;

    public int Fail() => _lastDelayTime = _lastDelayTime == 0 ? delayTimeLowerBound : Math.Min(_lastDelayTime << 1, delayTimeUpperBound);

    public void Success() => _lastDelayTime = 0;
}
