# Elevator Control System – Project Report

## 1. Introduction
The Elevator Control System (ECS) is a C#-based application that simulates and manages elevator operations in a multi-floor building. It focuses on reliability, safety, and efficiency, providing a GUI to visualize elevator states, floor requests, and movement using a State Design Pattern.

## 2. Problem Statement
Modern buildings require elevators that respond efficiently to user requests while ensuring safety and smooth operation. The problem is to design and implement a software system that:
- Accepts internal and external floor requests.
- Optimizes elevator movement and reduces wait/travel time.
- Ensures safe state transitions and provides clear feedback via a GUI.
- Maintains logs/history for evaluation and troubleshooting.

## 3. Proposed Solution
- Implement a modular ECS using the State Design Pattern to model states (Idle, MovingUp, MovingDown, DoorOpen, DoorClosed, Maintenance).
- Use a queue/scheduling mechanism (e.g., up/down request queues) to handle requests.
- Provide a Windows Forms/WPF GUI to visualize floors, direction, door status, and logs.
- Persist log data to a database for analysis and audits.

## 4. Aims and Objectives
- Design a robust, extensible elevator controller.
- Implement core states and transitions safely.
- Provide a responsive GUI for operation and testing.
- Log all critical events for traceability.
- Evaluate system correctness via Black Box and White Box testing.

## 5. Project Plan

### 5.a. Weekly Schedule
| Week | Milestone | Deliverables |
|------|-----------|--------------|
| 1 | Requirements & Design | Use cases, diagrams, draft architecture |
| 2 | State Pattern Skeleton | Interfaces, base states, transitions |
| 3 | Core Movement | Moving up/down logic, request queues |
| 4 | GUI Prototype | Floor panel, indicators, basic controls |
| 5 | Persistence Layer | DB schema, logging integration |
| 6 | Advanced Features | Door timing, emergency/maintenance |
| 7 | Testing | Test cases, test data, fixes |
| 8 | Evaluation & Report | Final validation, documentation |

### 5.b. Functional Requirements
- Accept floor requests from inside the elevator and hall calls.
- Move elevator up/down based on request scheduling.
- Open/close doors when arriving at target floors.
- Display current floor, direction, and door status.
- Log events (requests, arrivals, door actions, errors).

### 5.c. Non-Functional Requirements
- Reliability: Safe state transitions with error handling.
- Performance: Quick response to requests (<100ms UI update latency typical).
- Scalability: Support configurable number of floors/elevators.
- Usability: Intuitive GUI with clear indicators.
- Maintainability: Clean separation of concerns, SOLID principles.

## 6. System/Technical Requirement

### 6.a. Hardware Requirements
- Development machine with 8 GB RAM or higher.
- Multi-core CPU recommended.
- 500 MB free storage for project, logs, and DB.

### 6.b. Software Requirements
- Windows OS.
- .NET SDK (version matching the project, e.g., .NET 6/7).
- IDE: Visual Studio or VS Code with C# extension.
- Database: SQLite/SQL Server Express.

## 7. System Design

### 7.a. Use Case Diagram
- Actors: Passenger (Inside Elevator), Hall User (Outside), Maintenance Staff.
- Use cases: Call Elevator, Select Floor, Open/Close Door, Emergency Stop, Clear Logs.
- See Figure 1 in Appendix.

### 7.b. Activity Diagram
- Main flow: Receive request → Determine direction → Move → Arrive → Open door → Close door → Update logs.
- Alternate flows: Conflicting requests, maintenance mode, emergency stop.
- See Figure 2 in Appendix.

### 7.c. Class Diagram
- Core types: `ElevatorController`, `IState`, `IdleState`, `MovingUpState`, `MovingDownState`, `DoorOpenState`, `DoorClosedState`, `RequestQueue`, `Logger`, `Repository`.
- See Figure 3 in Appendix.

### 7.d. ER Diagram
- Entities: `LogEntry(id, timestamp, eventType, floor, message)`, optional `Request(id, floor, direction, status)`.
- Relationships: `Request` generates `LogEntry`.
- See Figure 4/ER reference in Appendix.

## 8. Tech Stack Implementation

### 8.a. Language Used
- C# (.NET Windows Forms/WPF for GUI)
- SQL (SQLite/SQL Server) for persistence

### 8.b. Database Used
- SQLite (file-based) or SQL Server Express. Connection via ADO.NET/Entity Framework (as used in project).

## 9. Prototype
- GUI with floor buttons, up/down indicators, current floor display, door status, and log panel.
- Simulated time-based movement between floors with state transitions.
- See Figure 4: Prototype of Elevator System in Appendix.

## 10. Testing and Evaluation Strategy
- Combine functional tests (use cases) with unit tests for states and controller.
- Automated tests for scheduling logic and boundary conditions.

### 10.a. Black Box Testing
- Input: sequences of hall/internal requests; Output: expected arrival order and door operations.
- Scenarios: single request, multiple same-direction requests, mixed directions, edge floors, emergency stop.

### 10.b. White Box Testing
- Unit tests on `ElevatorController` and state transitions.
- Coverage of queue operations, guard conditions, and error handling.

## 11. Implementation

### 11.a. State Design Pattern Implementation
- `IState` defines actions: `HandleRequest`, `Enter`, `Exit`, `Tick`.
- Concrete states implement behavior and trigger transitions via controller.
- Controller holds current state and delegates operations.

### 11.b. GUI Updates
- UI binds to controller events: floor changed, direction changed, door state changed, log appended.
- Update floor display, arrow indicators, and door visuals on events.

## 12. Testing
- Unit/integration tests executed after each milestone.
- Manual exploratory testing on GUI for usability and responsiveness.

## 13. Critical Evaluation
- Strengths: Clear modular design, testable states, responsive UI, persistent logs.
- Limitations: Single-elevator scheduling; simplified door/obstruction logic.
- Future Work: Multi-elevator coordination, predictive scheduling, accessibility improvements, richer analytics.

## 14. Conclusion
The project delivers a modular and testable Elevator Control System that demonstrates the State Design Pattern, a responsive GUI, and persistent logging. Testing confirms correctness for core scenarios, with a path for future extensions.

## 15. References
- Gamma et al., Design Patterns: Elements of Reusable Object-Oriented Software.
- Microsoft Docs: .NET, WinForms/WPF, ADO.NET/Entity Framework.
- SQLite/SQL Server official documentation.

## 16. Marking Matric with Self-Assessment
| Criterion | Weight | Self-Assessment | Evidence |
|----------|--------|-----------------|----------|
| Requirements & Design | 15% | Strong | Sections 2, 7 |
| Implementation Quality | 30% | Strong | Sections 8, 11 |
| Testing & Evaluation | 20% | Good | Sections 10, 12 |
| Documentation | 15% | Strong | This README |
| Innovation/Complexity | 10% | Moderate | State pattern, logging |
| Presentation/GUI | 10% | Good | Sections 9, 11.b |

## 17. Appendix (Example Contents)

### 17.a. GitHub Link to Complete Source Code
- Repository: [Add your GitHub URL here]

### 17.b. Figure 1: Use Case Diagram
- ![Use Case Diagram](docs/images/use-case-diagram.png)

### 17.c. Figure 2: Activity Diagram
- ![Activity Diagram](docs/images/activity-diagram.png)

### 17.d. Figure 3: Class Diagram
- ![Class Diagram](docs/images/class-diagram.png)

### 17.e. Figure 4: Prototype of Elevator System
- ![Prototype](docs/images/prototype.png)

### 17.f. Figure 5: Codebase of Moving up State
- See `MovingUpState` code snippet/screenshot: ![MovingUpState](docs/images/moving-up-state.png)

### 17.g. Figure 6: Codebase of Moving down State
- See `MovingDownState` code snippet/screenshot: ![MovingDownState](docs/images/moving-down-state.png)

### 17.h. Figure 7: Update Floor Display
- Screenshot: ![Update Floor Display](docs/images/update-floor-display.png)

### 17.i. Figure 8: Confirmation message shown when try to delete all log data
- Screenshot: ![Delete Confirmation](docs/images/delete-confirmation.png)

### 17.j. Figure 9: Delete all log data form the GUI and database table of content
- Screenshots: ![Delete Logs GUI](docs/images/delete-logs-gui.png) ![DB Table After Delete](docs/images/db-table-after-delete.png)
