// Arrow baseline, isolated behind production host adapters. See migration documentation.
namespace TidyCommercial {
using System;

namespace XrCode
{
    // One accepted SDK request owns its callbacks until it is closed and settled.
    // Timer callbacks capture this object, so a previous request cannot settle a newer one.
    internal sealed class FullscreenAdRequest
    {
        internal readonly EAdType Type;
        internal readonly EAdSource Source;
        internal bool Closed { get; private set; }
        internal bool Settled { get; private set; }
        private readonly Action<int> success;
        private readonly Action<string> failure;
        private readonly Action closedWithoutReward;
        private readonly Action<FullscreenAdRequest> release;

        internal FullscreenAdRequest(EAdType type, EAdSource source, Action<int> success,
            Action<string> failure, Action closedWithoutReward, Action<FullscreenAdRequest> release)
        {
            Type = type;
            Source = source;
            this.success = success;
            this.failure = failure;
            this.closedWithoutReward = closedWithoutReward;
            this.release = release;
        }

        internal bool TryReward(int amount)
        {
            if (Settled)
                return false;
            Settled = true;
            if (Closed)
                release(this);
            success?.Invoke(amount);
            return true;
        }

        internal bool MarkClosed()
        {
            if (Closed)
                return false;
            Closed = true;
            if (Settled)
                release(this);
            return true;
        }

        internal void ResolveClosedWithoutReward()
        {
            if (!Closed || Settled)
                return;
            Settled = true;
            release(this);
            if (closedWithoutReward != null)
                closedWithoutReward();
            else
                success?.Invoke(1);
        }

        internal void Fail(string message)
        {
            // Display failure is terminal even if reward notification was received first.
            Closed = true;
            release(this);
            if (Settled)
                return;
            Settled = true;
            failure?.Invoke(message);
        }

        internal void Cancel()
        {
            Closed = true;
            Settled = true;
            release(this);
        }
    }
}

}
