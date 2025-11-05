using ElevatorControlSystem.Core;

namespace ElevatorControlSystem.States
{
    /// <summary>
    /// Doors Open State - Elevator stationary with doors open
    /// </summary>
    public class DoorsOpenState : IElevatorState
    {
        public string GetStateName() => "DOORS OPEN";

        public void MoveToFloor(ElevatorContext context, int targetFloor)
        {
            // Must close doors before moving
            context.OnStateChanged?.Invoke("CLOSE DOORS FIRST");
        }

        public void OpenDoors(ElevatorContext context)
        {
            context.OnStateChanged?.Invoke("DOORS ALREADY OPEN");
        }

        public void CloseDoors(ElevatorContext context)
        {
            context.AreDoorsOpen = false;
            context.SetState(new IdleState(), "READY");
        }
    }
}

