namespace ElevatorControlSystem.States
{
    /// <summary>
    /// State Pattern Interface - Defines the contract for all elevator states
    /// </summary>
    public interface IElevatorState
    {
        void MoveToFloor(Core.ElevatorContext context, int targetFloor);
        void OpenDoors(Core.ElevatorContext context);
        void CloseDoors(Core.ElevatorContext context);
        string GetStateName();
    }
}

