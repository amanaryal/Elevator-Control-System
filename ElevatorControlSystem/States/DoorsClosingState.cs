using ElevatorControlSystem.Core;

namespace ElevatorControlSystem.States
{
    /// <summary>
    /// Doors Closing State - Transition state while doors are closing
    /// </summary>
    public class DoorsClosingState : IElevatorState
    {
        public string GetStateName() => "DOORS CLOSING";

        public void MoveToFloor(ElevatorContext context, int targetFloor)
        {
            // Wait for doors to close, then move
            context.AreDoorsOpen = false;
            context.SetState(new IdleState(), "READY");
            context.State.MoveToFloor(context, targetFloor);
        }

        public void OpenDoors(ElevatorContext context)
        {
            // Reopen doors (safety feature)
            context.AreDoorsOpen = true;
            context.SetState(new DoorsOpenState(), "DOORS REOPENING");
        }

        public void CloseDoors(ElevatorContext context)
        {
            context.OnStateChanged?.Invoke("DOORS CLOSING");
        }
    }
}

