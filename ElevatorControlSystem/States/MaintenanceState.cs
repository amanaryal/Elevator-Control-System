using ElevatorControlSystem.Core;

namespace ElevatorControlSystem.States
{
    /// <summary>
    /// Maintenance State - System under maintenance
    /// </summary>
    public class MaintenanceState : IElevatorState
    {
        public string GetStateName() => "MAINTENANCE MODE";

        public void MoveToFloor(ElevatorContext context, int targetFloor)
        {
            context.OnStateChanged?.Invoke("MAINTENANCE - OUT OF SERVICE");
        }

        public void OpenDoors(ElevatorContext context)
        {
            context.AreDoorsOpen = true;
            context.OnStateChanged?.Invoke("MAINTENANCE - DOORS OPEN");
        }

        public void CloseDoors(ElevatorContext context)
        {
            context.AreDoorsOpen = false;
            context.OnStateChanged?.Invoke("MAINTENANCE - DOORS CLOSED");
        }
    }
}

