using System.Collections.Generic;
using SecondScratch.Shared;

namespace SecondScratch.ThreadSafe.LockableObject
{
    public abstract class AbstractLockableObjectAggregator : ILockableObject
    {
        private readonly object _lock = new();
        
        public ConditionalEvent OnReadyForLock { get; }
        
        protected AbstractLockableObjectAggregator()
        {
            OnReadyForLock = new ConditionalEvent(TryLock);
        }

        public abstract IEnumerable<ILockableObject> EnumerateLockableObjects();
        
        public bool TryLock()
        {
            var locked = true;
            lock (_lock)
            {
                foreach (var lockableObject in EnumerateLockableObjects())
                {
                    locked &= lockableObject.TryLock();
                    if (!locked)
                        break;
                }

                if (locked)
                    return true;

                foreach (var lockableObject in EnumerateLockableObjects())
                    lockableObject.TryRelease();

                return false;
            }
        }
        
        public void TryRelease()
        {
            foreach (var lockableObject in EnumerateLockableObjects())
                lockableObject.TryRelease();
            
            OnReadyForLock.Invoke();
        }

        public void Release()
        {
            foreach (var lockableObject in EnumerateLockableObjects())
                lockableObject.Release();
            
            OnReadyForLock.Invoke();
        }
    }
}