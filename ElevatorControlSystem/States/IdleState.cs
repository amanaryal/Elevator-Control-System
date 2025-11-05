using ElevatorControlSystem.Core;

namespace ElevatorControlSystem.States
{
    /// <summary>
    /// Idle State - Elevator is stationary with doors closed
    /// </summary>
    public class IdleState : IElevatorState
    {
        public string GetStateName() => "IDLE";

        public void MoveToFloor(ElevatorContext context, int targetFloor)
        {
            if (context.CurrentFloor != targetFloor)
            {
                context.AreDoorsOpen = false;
                context.SetState(new MovingState(), "MOVING");
            }
            else
            {
                context.SetState(new DoorsOpenState(), "READY - Same Floor");
                context.AreDoorsOpen = true;
            }
        }

        public void OpenDoors(ElevatorContext context)
        {
            if (!context.AreDoorsOpen)
            {
                context.AreDoorsOpen = true;
                context.SetState(new DoorsOpenState(), "DOORS OPEN");
            }
            else
            {
                context.OnStateChanged?.Invoke("DOORS ALREADY OPEN");
            }
        }

        public void CloseDoors(ElevatorContext context)
        {
            if (context.AreDoorsOpen)
            {
                context.AreDoorsOpen = false;
                context.OnStateChanged?.Invoke("DOORS CLOSED");
            }
            else
            {
                context.OnStateChanged?.Invoke("DOORS ALREADY CLOSED");
            }
        }
    }
}

