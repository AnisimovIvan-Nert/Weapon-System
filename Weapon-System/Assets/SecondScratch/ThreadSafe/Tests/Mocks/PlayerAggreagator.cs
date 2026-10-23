using System.Collections.Generic;
using SecondScratch.ThreadSafe.Commands;
using SecondScratch.ThreadSafe.LockableObject;

namespace SecondScratch.ThreadSafe.Tests.Mocks
{
    public class PlayerAggregator : AbstractLockableObjectAggregator
    {
        public Player Player1 { get; private set; }
        public Player Player2 { get; private set; }

        public static PlayerAggregator Create()
        {
            return new PlayerAggregator
            {
                Player1 = new Player(),
                Player2 = new Player()
            };
        }
        
        public void IncreaseHealth(int value)
        {
            Player1.IncreaseHealth(value);
            Player2.IncreaseHealth(value);
        }
        
        public override IEnumerable<ILockableObject> EnumerateLockableObjects()
        {
            yield return Player1;
            yield return Player2;
        }
        
        public IncreaseHealthCommand CreateIncreaseHealthCommand(int value, ICommandDependency? dependency = null) =>
            new(this, value, dependency);

        public class IncreaseHealthCommand : AbstractCommand<PlayerAggregator>
        {
            private readonly int _value;

            public IncreaseHealthCommand(PlayerAggregator target, int value, ICommandDependency? dependency = null)
                : base(target, dependency)
            {
                _value = value;
            }

            protected override void InnerExecute() => TypedTarget.IncreaseHealth(_value);
        }
    }
}