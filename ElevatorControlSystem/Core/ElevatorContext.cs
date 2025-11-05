using System;
using ElevatorControlSystem.States;

namespace ElevatorControlSystem.Core
{
    /// <summary>
    /// Context class for State Design Pattern - Manages elevator state and operations
    /// </summary>
    public class ElevatorContext
    {
        public int CurrentFloor { get; set; }
        public IElevatorState State { get; set; }
        public Action<string> OnStateChanged { get; set; }
        public bool AreDoorsOpen { get; set; }

        public ElevatorContext()
        {
            CurrentFloor = 0; // Ground Floor
            State = new States.IdleState();
            AreDoorsOpen = false;
            OnStateChanged?.Invoke("READY");
        }

        public void RequestFloor(int floor)
        {
            State.MoveToFloor(this, floor);
        }

        public void OpenDoors()
        {
            State.OpenDoors(this);
        }

        public void CloseDoors()
        {
            State.CloseDoors(this);
        }

        public void SetState(IElevatorState newState, string message)
        {
            State = newState;
            OnStateChanged?.Invoke(message);
        }
    }
}

