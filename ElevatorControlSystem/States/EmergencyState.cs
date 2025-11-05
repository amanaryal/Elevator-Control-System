using ElevatorControlSystem.Core;

namespace ElevatorControlSystem.States
{
    /// <summary>
    /// Emergency State - System halted
    /// </summary>
    public class EmergencyState : IElevatorState
    {
        public string GetStateName() => "EMERGENCY STOP";

        public void MoveToFloor(ElevatorContext context, int targetFloor)
        {
            context.OnStateChanged?.Invoke("EMERGENCY - CANNOT MOVE");
        }

        public void OpenDoors(ElevatorContext context)
        {
            // Allow door opening in emergency
            context.AreDoorsOpen = true;
            context.OnStateChanged?.Invoke("EMERGENCY - DOORS OPEN");
        }

        public void CloseDoors(ElevatorContext context)
        {
            context.AreDoorsOpen = false;
            context.OnStateChanged?.Invoke("EMERGENCY - DOORS CLOSED");
        }
    }
}

