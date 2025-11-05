using ElevatorControlSystem.Core;

namespace ElevatorControlSystem.States
{
    /// <summary>
    /// Moving State - Elevator is in motion between floors
    /// </summary>
    public class MovingState : IElevatorState
    {
        public string GetStateName() => "MOVING";

        public void MoveToFloor(ElevatorContext context, int targetFloor)
        {
            // Already moving - update target if needed
            context.SetState(new ArrivingState(), $"ARRIVING AT FLOOR {(targetFloor == 0 ? "G" : "1")}");
        }

        public void OpenDoors(ElevatorContext context)
        {
            context.OnStateChanged?.Invoke("CANNOT OPEN - ELEVATOR MOVING");
        }

        public void CloseDoors(ElevatorContext context)
        {
            context.OnStateChanged?.Invoke("DOORS CLOSED - MOVING");
        }
    }
}

