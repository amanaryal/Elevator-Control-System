using ElevatorControlSystem.Core;

namespace ElevatorControlSystem.States
{
    /// <summary>
    /// Arriving State - Elevator has reached destination
    /// </summary>
    public class ArrivingState : IElevatorState
    {
        public string GetStateName() => "ARRIVING";

        public void MoveToFloor(ElevatorContext context, int targetFloor)
        {
            if (context.CurrentFloor == targetFloor)
            {
                OpenDoors(context);
            }
            else
            {
                context.SetState(new MovingState(), "MOVING TO NEW FLOOR");
                context.State.MoveToFloor(context, targetFloor);
            }
        }

        public void OpenDoors(ElevatorContext context)
        {
            context.AreDoorsOpen = true;
            context.SetState(new DoorsOpenState(), "DOORS OPEN");
        }

        public void CloseDoors(ElevatorContext context)
        {
            context.OnStateChanged?.Invoke("ARRIVED - OPENING DOORS");
            OpenDoors(context);
        }
    }
}

