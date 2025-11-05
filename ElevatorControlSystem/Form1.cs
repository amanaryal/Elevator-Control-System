using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ElevatorControlSystem.Core;
using ElevatorControlSystem.States;

namespace ElevatorControlSystem
{
    public partial class Form1 : Form
    {
        // Elevator components
        private ElevatorContext elevatorContext;
        private DatabaseManager dbManager;
        private BackgroundWorker bgWorker;

        // Animation
        private Timer animationTimer;
        private Timer autoCloseTimer;
        private int elevatorY;
        private int targetY;
        private bool isMoving;
        private bool doorsOpen;
        private int doorAnimationProgress;

        // UI Components
        private Panel elevatorShaft;
        private Panel elevatorCar;
        private Panel controlPanel;
        private Panel logPanel;
        private Label floorDisplay;
        private Label controlPanelDisplay;
        private Label statusLabel;
        private Label doorsLabel;
        private Label directionLabel;
        private Button groundBtn;
        private Button firstBtn;
        private Button openBtn;
        private Button closeBtn;
        private Button emergencyBtn;
        private Button viewLogBtn;
        private Button clearLogBtn;
        private Button exportBtn;
        private DataGridView logGrid;
        private PictureBox directionIndicator;
        private Label titleLabel;
        private Panel shaftArea;
        private Panel floor1Structure;
        private Panel floor0Structure;

        // Floor positions and dimensions
        private int groundFloorY;
        private int firstFloorY;
        private int floorHeight;
        private int cabinHeight;

        // Session logging (UI shows only in-memory session logs)
        private DataTable sessionLogTable;
        private int sessionLogId = 1;

        // Delegation for logging
        private delegate void LogEventDelegate(string action);
        private event LogEventDelegate OnElevatorAction;

        // Responsive layout variables
        private const int MIN_WIDTH = 1000;
        private const int MIN_HEIGHT = 600;

        public Form1()
        {
            InitializeComponent();
            InitializeElevatorSystem();
            SetupUI();

            // Enable responsive resizing
            this.Resize += Form1_Resize;
            this.MinimumSize = new Size(MIN_WIDTH, MIN_HEIGHT);
            this.Load += Form1_Load;
        }

        private void InitializeElevatorSystem()
        {
            try
            {
                // Initialize database
                dbManager = new DatabaseManager();

                // Initialize elevator context with state pattern
                elevatorContext = new ElevatorContext();
                elevatorContext.OnStateChanged += (status) =>
                {
                    if (statusLabel != null && statusLabel.InvokeRequired)
                        statusLabel.Invoke(new Action(() => statusLabel.Text = "● " + status));
                    else if (statusLabel != null)
                        statusLabel.Text = "● " + status;
                };

                // Setup background worker for async database operations
                bgWorker = new BackgroundWorker();
                bgWorker.DoWork += BgWorker_DoWork;
                bgWorker.RunWorkerCompleted += BgWorker_Completed;

                // Setup animation timer
                animationTimer = new Timer();
                animationTimer.Interval = 20; // 50 FPS
                animationTimer.Tick += AnimationTimer_Tick;

                // Setup logging delegation
                OnElevatorAction += LogAction;

                // Initialize positions
                elevatorY = 0;
                targetY = 0;
                doorAnimationProgress = 0;
                doorsOpen = false;
                cabinHeight = 120;

                // Initialize session log (in-memory)
                InitializeSessionLog();

                // Initialize auto-close timer
                autoCloseTimer = new Timer();
                autoCloseTimer.Interval = 3000;
                autoCloseTimer.Tick += AutoCloseTimer_Tick;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"System initialization failed: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SetupUI()
        {
            // Form setup
            this.Text = "ELEVATOR CONTROL SYSTEM";
            this.Size = new Size(1220, 700);
            this.BackColor = Color.FromArgb(10, 15, 30);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.StartPosition = FormStartPosition.CenterScreen;

            // Title
            titleLabel = new Label
            {
                Text = "ELEVATOR CONTROL SYSTEM",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            this.Controls.Add(titleLabel);

            CreateElevatorShaft();
            CreateControlPanel();
            CreateLogPanel();

            // Initial layout
            RepositionControls();
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            if (this.WindowState != FormWindowState.Minimized)
            {
                RepositionControls();
            }
        }

        private void RepositionControls()
        {
            int formWidth = this.ClientSize.Width;
            int formHeight = this.ClientSize.Height;

            int margin = Math.Max(15, formWidth / 80);
            int spacing = Math.Max(15, formWidth / 100);

            if (titleLabel != null)
            {
                titleLabel.Size = new Size(formWidth - (margin * 2), Math.Max(50, formHeight / 14));
                titleLabel.Location = new Point(margin, margin);
            }

            int titleHeight = titleLabel != null ? titleLabel.Height + margin : 60;
            int contentHeight = formHeight - titleHeight - (margin * 2);
            int contentY = titleHeight + margin;

            int totalWidth = formWidth - (margin * 2) - (spacing * 2);
            int shaftWidth = Math.Max(300, Math.Min(400, (int)(totalWidth * 0.30)));
            int controlWidth = Math.Max(320, Math.Min(420, (int)(totalWidth * 0.32)));
            int logWidth = totalWidth - shaftWidth - controlWidth;

            if (elevatorShaft != null)
            {
                elevatorShaft.Location = new Point(margin, contentY);
                elevatorShaft.Size = new Size(shaftWidth, contentHeight);
                ResizeElevatorShaft();
            }

            if (controlPanel != null)
            {
                controlPanel.Location = new Point(margin + shaftWidth + spacing, contentY);
                controlPanel.Size = new Size(controlWidth, contentHeight);
                ResizeControlPanel();
            }

            if (logPanel != null)
            {
                logPanel.Location = new Point(margin + shaftWidth + controlWidth + (spacing * 2), contentY);
                logPanel.Size = new Size(logWidth, contentHeight);
                ResizeLogPanel();
            }
        }

        private void ResizeElevatorShaft()
        {
            if (elevatorShaft == null || elevatorCar == null) return;

            int width = elevatorShaft.Width;
            int height = elevatorShaft.Height;

            cabinHeight = 140;
            floorHeight = 180;

            // Shaft area
            if (shaftArea != null)
            {
                shaftArea.Size = new Size(width - 20, height);
                shaftArea.Location = new Point(10, 0);

                int shaftWidth = shaftArea.Width;
                int cabinWidth = Math.Min(200, shaftWidth - 40);

                // Calculate floor positions - floors are FIXED structures
                firstFloorY = 30;
                groundFloorY = height - floorHeight - 30;

                // Floor structures (STATIC)
                if (floor0Structure != null)
                {
                    floor0Structure.Size = new Size(shaftWidth, floorHeight);
                    floor0Structure.Location = new Point(0, groundFloorY);
                }

                if (floor1Structure != null)
                {
                    floor1Structure.Size = new Size(shaftWidth, floorHeight);
                    floor1Structure.Location = new Point(0, firstFloorY);
                }

                // Elevator cabin size
                elevatorCar.Size = new Size(cabinWidth, cabinHeight);

                // Initial position - cabin starts BELOW ground floor (underground)
                if (elevatorContext.CurrentFloor == 0)
                {
                    // Position cabin to be centered in ground floor opening
                    elevatorY = groundFloorY + (floorHeight - cabinHeight) / 2;
                    targetY = elevatorY;
                }
                else
                {
                    elevatorY = firstFloorY + (floorHeight - cabinHeight) / 2;
                    targetY = elevatorY;
                }

                elevatorCar.Location = new Point((shaftWidth - cabinWidth) / 2, elevatorY);
            }

            // Position direction indicator
            if (directionIndicator != null)
            {
                directionIndicator.Location = new Point(10, 10);
            }
        }

        private void ResizeControlPanel()
        {
            if (controlPanel == null) return;

            int width = controlPanel.Width;
            int height = controlPanel.Height;
            int margin = 20;

            var displayBox = controlPanel.Controls.Find("displayBox", false);
            if (displayBox.Length > 0)
            {
                displayBox[0].Width = width - (margin * 2);
            }

            var statusPanel = controlPanel.Controls.Find("statusPanel", false);
            if (statusPanel.Length > 0)
            {
                statusPanel[0].Width = width - (margin * 2);
            }

            if (openBtn != null && closeBtn != null)
            {
                int btnWidth = (width - (margin * 3)) / 2;
                openBtn.Width = btnWidth;
                closeBtn.Width = btnWidth;
                closeBtn.Location = new Point(margin + btnWidth + margin, closeBtn.Location.Y);
            }

            if (emergencyBtn != null)
            {
                emergencyBtn.Width = width - (margin * 2);
                emergencyBtn.Location = new Point(margin, height - 60);
            }

            if (groundBtn != null && firstBtn != null)
            {
                int btnWidth = (width - (margin * 3)) / 2;
                groundBtn.Width = btnWidth;
                firstBtn.Width = btnWidth;
                firstBtn.Location = new Point(margin + btnWidth + margin, firstBtn.Location.Y);
            }
        }

        private void ResizeLogPanel()
        {
            if (logPanel == null || logGrid == null) return;

            int width = logPanel.Width;
            int height = logPanel.Height;
            int margin = 20;

            logGrid.Size = new Size(width - (margin * 2), height - 120);
            logGrid.Location = new Point(margin, 115);

            // Reconfigure columns after resize to ensure visibility
            if (logGrid.DataSource != null && logGrid.Columns.Count > 0)
            {
                var action = logGrid.Columns.Contains("Action") ? logGrid.Columns["Action"] : null;
                if (action != null)
                {
                    action.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    action.MinimumWidth = 140;
                }
            }
        }

        private void CreateElevatorShaft()
        {
            elevatorShaft = new Panel
            {
                BackColor = Color.FromArgb(15, 25, 45),
                BorderStyle = BorderStyle.None,
                Name = "elevatorShaft"
            };
            elevatorShaft.Paint += ElevatorShaft_Paint;
            SetDoubleBuffered(elevatorShaft);
            this.Controls.Add(elevatorShaft);

            // Shaft area
            shaftArea = new Panel
            {
                Size = new Size(380, 540),
                Location = new Point(10, 0),
                BackColor = Color.FromArgb(10, 15, 30),
                BorderStyle = BorderStyle.None,
                Name = "shaftArea"
            };
            shaftArea.Paint += ShaftArea_Paint;
            SetDoubleBuffered(shaftArea);
            elevatorShaft.Controls.Add(shaftArea);

            // FLOOR 1 STRUCTURE (STATIC)
            floor1Structure = new Panel
            {
                Size = new Size(380, 180),
                Location = new Point(0, 30),
                BackColor = Color.Transparent,
                Name = "floor1Structure"
            };
            floor1Structure.Paint += Floor1Structure_Paint;
            SetDoubleBuffered(floor1Structure);
            shaftArea.Controls.Add(floor1Structure);

            // FLOOR 0 STRUCTURE (STATIC)
            floor0Structure = new Panel
            {
                Size = new Size(380, 180),
                Location = new Point(0, 360),
                BackColor = Color.Transparent,
                Name = "floor0Structure"
            };
            floor0Structure.Paint += Floor0Structure_Paint;
            SetDoubleBuffered(floor0Structure);
            shaftArea.Controls.Add(floor0Structure);

            // Direction indicator
            directionIndicator = new PictureBox
            {
                Size = new Size(50, 50),
                Location = new Point(10, 10),
                BackColor = Color.Transparent
            };
            directionIndicator.Paint += DirectionIndicator_Paint;
            shaftArea.Controls.Add(directionIndicator);
            directionIndicator.BringToFront();

            // Elevator Car (MOVES between floors)
            elevatorCar = new Panel
            {
                Size = new Size(180, cabinHeight),
                Location = new Point(100, 0),
                BackColor = Color.Transparent
            };
            elevatorCar.Paint += ElevatorCar_Paint;
            SetDoubleBuffered(elevatorCar);
            shaftArea.Controls.Add(elevatorCar);
            elevatorCar.BringToFront();
        }

        private void Floor0Structure_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Panel floor = (Panel)sender;
            int width = floor.Width;
            int height = floor.Height;

            // Enhanced floor platform - TOP part with marble texture
            int platformHeight = 25;

            // Marble base color
            using (LinearGradientBrush platformBrush = new LinearGradientBrush(
                new Rectangle(0, 0, width, platformHeight),
                Color.FromArgb(235, 235, 240),
                Color.FromArgb(215, 215, 220),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(platformBrush, 0, 0, width, platformHeight);
            }

            // Add realistic marble veins
            Random rand = new Random(12345);
            using (Pen veinPen = new Pen(Color.FromArgb(40, 180, 180, 185), 2))
            {
                for (int i = 0; i < 5; i++)
                {
                    int startX = rand.Next(0, width);
                    int startY = rand.Next(0, platformHeight);
                    int endX = rand.Next(0, width);
                    int endY = rand.Next(0, platformHeight);
                    g.DrawBezier(veinPen,
                        startX, startY,
                        rand.Next(0, width), rand.Next(0, platformHeight),
                        rand.Next(0, width), rand.Next(0, platformHeight),
                        endX, endY);
                }
            }

            // Shine effect on marble
            using (Pen shinePen = new Pen(Color.FromArgb(80, 255, 255, 255), 3))
            {
                g.DrawLine(shinePen, 10, 5, width - 10, 5);
            }

            // Opening for elevator (middle section)
            int openingY = platformHeight;
            int openingHeight = height - (platformHeight * 2);

            // Left wall with brick texture and shadows
            using (LinearGradientBrush wallBrush = new LinearGradientBrush(
                new Rectangle(0, openingY, 80, openingHeight),
                Color.FromArgb(245, 240, 235),
                Color.FromArgb(225, 220, 215),
                LinearGradientMode.Horizontal))
            {
                g.FillRectangle(wallBrush, 0, openingY, 80, openingHeight);
            }

            // Brick pattern on left wall
            using (Pen brickPen = new Pen(Color.FromArgb(100, 200, 200, 200), 1))
            {
                int brickHeight = 15;
                for (int y = openingY; y < openingY + openingHeight; y += brickHeight)
                {
                    g.DrawLine(brickPen, 0, y, 80, y);
                    // Staggered vertical lines
                    if ((y - openingY) / brickHeight % 2 == 0)
                    {
                        for (int x = 0; x < 80; x += 40)
                            g.DrawLine(brickPen, x, y, x, Math.Min(y + brickHeight, openingY + openingHeight));
                    }
                    else
                    {
                        for (int x = 20; x < 80; x += 40)
                            g.DrawLine(brickPen, x, y, x, Math.Min(y + brickHeight, openingY + openingHeight));
                    }
                }
            }

            // Floor number label on left wall
            using (Font floorFont = new Font("Segoe UI", 36, FontStyle.Bold))
            using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(100, 100, 105)))
            {
                string floorText = "G";
                SizeF textSize = g.MeasureString(floorText, floorFont);
                float textX = 40 - (textSize.Width / 2);
                float textY = openingY + (openingHeight / 2) - (textSize.Height / 2);
                g.DrawString(floorText, floorFont, textBrush, textX, textY);
            }

            // Right wall with brick texture
            using (LinearGradientBrush wallBrush = new LinearGradientBrush(
                new Rectangle(width - 80, openingY, 80, openingHeight),
                Color.FromArgb(225, 220, 215),
                Color.FromArgb(245, 240, 235),
                LinearGradientMode.Horizontal))
            {
                g.FillRectangle(wallBrush, width - 80, openingY, 80, openingHeight);
            }

            // Brick pattern on right wall
            using (Pen brickPen = new Pen(Color.FromArgb(100, 200, 200, 200), 1))
            {
                int brickHeight = 15;
                for (int y = openingY; y < openingY + openingHeight; y += brickHeight)
                {
                    g.DrawLine(brickPen, width - 80, y, width, y);
                    if ((y - openingY) / brickHeight % 2 == 0)
                    {
                        for (int x = width - 80; x < width; x += 40)
                            g.DrawLine(brickPen, x, y, x, Math.Min(y + brickHeight, openingY + openingHeight));
                    }
                    else
                    {
                        for (int x = width - 60; x < width; x += 40)
                            g.DrawLine(brickPen, x, y, x, Math.Min(y + brickHeight, openingY + openingHeight));
                    }
                }
            }

            // Enhanced floor platform - BOTTOM part with marble texture
            using (LinearGradientBrush platformBrush = new LinearGradientBrush(
                new Rectangle(0, height - platformHeight, width, platformHeight),
                Color.FromArgb(215, 215, 220),
                Color.FromArgb(235, 235, 240),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(platformBrush, 0, height - platformHeight, width, platformHeight);
            }

            // Add marble veins to bottom
            rand = new Random(11111);
            using (Pen veinPen = new Pen(Color.FromArgb(40, 180, 180, 185), 2))
            {
                for (int i = 0; i < 5; i++)
                {
                    int startX = rand.Next(0, width);
                    int startY = rand.Next(height - platformHeight, height);
                    int endX = rand.Next(0, width);
                    int endY = rand.Next(height - platformHeight, height);
                    g.DrawBezier(veinPen,
                        startX, startY,
                        rand.Next(0, width), rand.Next(height - platformHeight, height),
                        rand.Next(0, width), rand.Next(height - platformHeight, height),
                        endX, endY);
                }
            }

            // 3D edge effect
            using (Pen darkEdge = new Pen(Color.FromArgb(150, 150, 150), 3))
            {
                g.DrawLine(darkEdge, 0, height - platformHeight, width, height - platformHeight);
            }
            using (Pen lightEdge = new Pen(Color.FromArgb(255, 255, 255), 2))
            {
                g.DrawLine(lightEdge, 0, height - platformHeight + 3, width, height - platformHeight + 3);
            }

            // Decorative metal border
            using (Pen borderPen = new Pen(Color.FromArgb(120, 120, 120), 3))
            {
                g.DrawRectangle(borderPen, 2, 2, width - 4, height - 4);
            }
        }

        private void Floor1Structure_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Panel floor = (Panel)sender;
            int width = floor.Width;
            int height = floor.Height;

            // Enhanced floor platform - TOP part with marble texture
            int platformHeight = 25;

            using (LinearGradientBrush platformBrush = new LinearGradientBrush(
                new Rectangle(0, 0, width, platformHeight),
                Color.FromArgb(235, 235, 240),
                Color.FromArgb(215, 215, 220),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(platformBrush, 0, 0, width, platformHeight);
            }

            // Add realistic marble veins
            Random rand = new Random(22222);
            using (Pen veinPen = new Pen(Color.FromArgb(40, 180, 180, 185), 2))
            {
                for (int i = 0; i < 5; i++)
                {
                    int startX = rand.Next(0, width);
                    int startY = rand.Next(0, platformHeight);
                    int endX = rand.Next(0, width);
                    int endY = rand.Next(0, platformHeight);
                    g.DrawBezier(veinPen,
                        startX, startY,
                        rand.Next(0, width), rand.Next(0, platformHeight),
                        rand.Next(0, width), rand.Next(0, platformHeight),
                        endX, endY);
                }
            }

            // Shine effect
            using (Pen shinePen = new Pen(Color.FromArgb(80, 255, 255, 255), 3))
            {
                g.DrawLine(shinePen, 10, 5, width - 10, 5);
            }

            // Opening for elevator
            int openingY = platformHeight;
            int openingHeight = height - (platformHeight * 2);

            // Left wall with brick texture
            using (LinearGradientBrush wallBrush = new LinearGradientBrush(
                new Rectangle(0, openingY, 80, openingHeight),
                Color.FromArgb(245, 240, 235),
                Color.FromArgb(225, 220, 215),
                LinearGradientMode.Horizontal))
            {
                g.FillRectangle(wallBrush, 0, openingY, 80, openingHeight);
            }

            // Brick pattern
            using (Pen brickPen = new Pen(Color.FromArgb(100, 200, 200, 200), 1))
            {
                int brickHeight = 15;
                for (int y = openingY; y < openingY + openingHeight; y += brickHeight)
                {
                    g.DrawLine(brickPen, 0, y, 80, y);
                    if ((y - openingY) / brickHeight % 2 == 0)
                    {
                        for (int x = 0; x < 80; x += 40)
                            g.DrawLine(brickPen, x, y, x, Math.Min(y + brickHeight, openingY + openingHeight));
                    }
                    else
                    {
                        for (int x = 20; x < 80; x += 40)
                            g.DrawLine(brickPen, x, y, x, Math.Min(y + brickHeight, openingY + openingHeight));
                    }
                }
            }

            // Floor number on left wall
            using (Font floorFont = new Font("Segoe UI", 36, FontStyle.Bold))
            using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(100, 100, 105)))
            {
                string floorText = "1";
                SizeF textSize = g.MeasureString(floorText, floorFont);
                float textX = 40 - (textSize.Width / 2);
                float textY = openingY + (openingHeight / 2) - (textSize.Height / 2);
                g.DrawString(floorText, floorFont, textBrush, textX, textY);
            }

            // Right wall
            using (LinearGradientBrush wallBrush = new LinearGradientBrush(
                new Rectangle(width - 80, openingY, 80, openingHeight),
                Color.FromArgb(225, 220, 215),
                Color.FromArgb(245, 240, 235),
                LinearGradientMode.Horizontal))
            {
                g.FillRectangle(wallBrush, width - 80, openingY, 80, openingHeight);
            }

            // Brick pattern on right
            using (Pen brickPen = new Pen(Color.FromArgb(100, 200, 200, 200), 1))
            {
                int brickHeight = 15;
                for (int y = openingY; y < openingY + openingHeight; y += brickHeight)
                {
                    g.DrawLine(brickPen, width - 80, y, width, y);
                    if ((y - openingY) / brickHeight % 2 == 0)
                    {
                        for (int x = width - 80; x < width; x += 40)
                            g.DrawLine(brickPen, x, y, x, Math.Min(y + brickHeight, openingY + openingHeight));
                    }
                    else
                    {
                        for (int x = width - 60; x < width; x += 40)
                            g.DrawLine(brickPen, x, y, x, Math.Min(y + brickHeight, openingY + openingHeight));
                    }
                }
            }

            // Bottom platform
            using (LinearGradientBrush platformBrush = new LinearGradientBrush(
                new Rectangle(0, height - platformHeight, width, platformHeight),
                Color.FromArgb(215, 215, 220),
                Color.FromArgb(235, 235, 240),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(platformBrush, 0, height - platformHeight, width, platformHeight);
            }

            // Marble veins on bottom
            rand = new Random(55555);
            using (Pen veinPen = new Pen(Color.FromArgb(40, 180, 180, 185), 2))
            {
                for (int i = 0; i < 5; i++)
                {
                    int startX = rand.Next(0, width);
                    int startY = rand.Next(height - platformHeight, height);
                    int endX = rand.Next(0, width);
                    int endY = rand.Next(height - platformHeight, height);
                    g.DrawBezier(veinPen,
                        startX, startY,
                        rand.Next(0, width), rand.Next(height - platformHeight, height),
                        rand.Next(0, width), rand.Next(height - platformHeight, height),
                        endX, endY);
                }
            }

            // 3D edge
            using (Pen darkEdge = new Pen(Color.FromArgb(150, 150, 150), 3))
            {
                g.DrawLine(darkEdge, 0, height - platformHeight, width, height - platformHeight);
            }
            using (Pen lightEdge = new Pen(Color.FromArgb(255, 255, 255), 2))
            {
                g.DrawLine(lightEdge, 0, height - platformHeight + 3, width, height - platformHeight + 3);
            }

            // Metal border
            using (Pen borderPen = new Pen(Color.FromArgb(120, 120, 120), 3))
            {
                g.DrawRectangle(borderPen, 2, 2, width - 4, height - 4);
            }
        }

        private void DirectionIndicator_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color circleColor = isMoving ? Color.FromArgb(100, 150, 255) : Color.FromArgb(40, 60, 100);
            using (SolidBrush brush = new SolidBrush(circleColor))
            {
                g.FillEllipse(brush, 5, 5, 40, 40);
            }
            using (Pen pen = new Pen(Color.FromArgb(100, 150, 255), 2))
            {
                g.DrawEllipse(pen, 5, 5, 40, 40);
            }

            if (isMoving && elevatorY < targetY)
            {
                using (Pen arrowPen = new Pen(Color.White, 3))
                {
                    arrowPen.StartCap = LineCap.Round;
                    arrowPen.EndCap = LineCap.Round;
                    g.DrawLine(arrowPen, 25, 15, 25, 35);
                    g.DrawLine(arrowPen, 25, 35, 19, 29);
                    g.DrawLine(arrowPen, 25, 35, 31, 29);
                }
            }
            else if (isMoving)
            {
                using (Pen arrowPen = new Pen(Color.White, 3))
                {
                    arrowPen.StartCap = LineCap.Round;
                    arrowPen.EndCap = LineCap.Round;
                    g.DrawLine(arrowPen, 25, 35, 25, 15);
                    g.DrawLine(arrowPen, 25, 15, 19, 21);
                    g.DrawLine(arrowPen, 25, 15, 31, 21);
                }
            }
        }

        private void ShaftArea_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Panel shaft = (Panel)sender;
            int width = shaft.Width;
            int height = shaft.Height;

            // Shaft background
            using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                new Rectangle(0, 0, width, height),
                Color.FromArgb(10, 15, 30),
                Color.FromArgb(15, 20, 35),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(bgBrush, 0, 0, width, height);
            }

            // Guide rails (vertical lines)
            using (Pen guidePen = new Pen(Color.FromArgb(30, 45, 70), 2))
            {
                guidePen.DashStyle = DashStyle.Dash;
                g.DrawLine(guidePen, 70, 0, 70, height);
                g.DrawLine(guidePen, width - 70, 0, width - 70, height);
            }
        }

        private void CreateControlPanel()
        {
            controlPanel = new Panel
            {
                BackColor = Color.FromArgb(15, 25, 45),
                BorderStyle = BorderStyle.None,
                Name = "controlPanel"
            };
            controlPanel.Paint += (s, e) =>
            {
                e.Graphics.DrawRectangle(new Pen(Color.FromArgb(40, 60, 100), 2), 0, 0, controlPanel.Width - 1, controlPanel.Height - 1);
            };
            this.Controls.Add(controlPanel);

            Label title = new Label
            {
                Text = "CONTROL PANEL",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 150, 255),
                AutoSize = false,
                Size = new Size(360, 40),
                Location = new Point(0, 10),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            controlPanel.Controls.Add(title);

            Panel displayBox = new Panel
            {
                Size = new Size(320, 130),
                Location = new Point(20, 60),
                BackColor = Color.Black,
                BorderStyle = BorderStyle.None,
                Name = "displayBox",
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            displayBox.Paint += (s, e) =>
            {
                e.Graphics.DrawRectangle(new Pen(Color.FromArgb(100, 150, 255), 3), 0, 0, displayBox.Width - 1, displayBox.Height - 1);
            };
            controlPanel.Controls.Add(displayBox);

            Label displayLabel = new Label
            {
                Text = "CURRENT FLOOR",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.FromArgb(150, 180, 255),
                AutoSize = false,
                Size = new Size(displayBox.Width, 25),
                Location = new Point(0, 10),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            displayBox.Controls.Add(displayLabel);

            controlPanelDisplay = new Label
            {
                Text = "G",
                Font = new Font("Consolas", 60, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 255, 150),
                AutoSize = false,
                Size = new Size(displayBox.Width, 80),
                Location = new Point(0, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            displayBox.Controls.Add(controlPanelDisplay);

            Panel statusPanel = new Panel
            {
                Size = new Size(320, 85),
                Location = new Point(20, 205),
                BackColor = Color.Black,
                BorderStyle = BorderStyle.None,
                Name = "statusPanel",
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            statusPanel.Paint += (s, e) =>
            {
                e.Graphics.DrawRectangle(new Pen(Color.FromArgb(100, 150, 255), 2), 0, 0, statusPanel.Width - 1, statusPanel.Height - 1);
            };
            controlPanel.Controls.Add(statusPanel);

            Label statusTitle = new Label
            {
                Text = "STATUS",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(320, 20),
                Location = new Point(0, 5),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            statusPanel.Controls.Add(statusTitle);

            statusLabel = new Label
            {
                Text = "● READY",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(0, 255, 150),
                AutoSize = false,
                Size = new Size(300, 18),
                Location = new Point(10, 28),
                TextAlign = ContentAlignment.TopLeft,
                BackColor = Color.Transparent
            };
            statusPanel.Controls.Add(statusLabel);

            doorsLabel = new Label
            {
                Text = "Doors: CLOSED",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(300, 16),
                Location = new Point(10, 46),
                TextAlign = ContentAlignment.TopLeft,
                BackColor = Color.Transparent
            };
            statusPanel.Controls.Add(doorsLabel);

            directionLabel = new Label
            {
                Text = "Direction: IDLE",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(300, 16),
                Location = new Point(10, 64),
                TextAlign = ContentAlignment.TopLeft,
                BackColor = Color.Transparent
            };
            statusPanel.Controls.Add(directionLabel);

            Panel btnContainer = new Panel
            {
                Size = new Size(320, 75),
                Location = new Point(20, 305),
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            controlPanel.Controls.Add(btnContainer);

            groundBtn = CreateFloorButton("G", "GROUND", 10, Color.FromArgb(0, 200, 100));
            groundBtn.Click += (s, e) => ControlPanelFloorPressed(0);
            btnContainer.Controls.Add(groundBtn);

            firstBtn = CreateFloorButton("1", "FIRST", 170, Color.FromArgb(100, 150, 255));
            firstBtn.Click += (s, e) => ControlPanelFloorPressed(1);
            btnContainer.Controls.Add(firstBtn);

            Panel doorButtonContainer = new Panel
            {
                Size = new Size(320, 55),
                Location = new Point(20, 395),
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            controlPanel.Controls.Add(doorButtonContainer);

            openBtn = CreateDoorButton("◄►", "OPEN", 10, 2);
            openBtn.Click += (s, e) => OpenDoors();
            doorButtonContainer.Controls.Add(openBtn);

            closeBtn = CreateDoorButton("►◄", "CLOSE", 170, 2);
            closeBtn.Click += (s, e) => CloseDoors();
            doorButtonContainer.Controls.Add(closeBtn);

            emergencyBtn = new Button
            {
                Text = "⚠ EMERGENCY STOP",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Size = new Size(320, 55),
                Location = new Point(20, 460),
                BackColor = Color.FromArgb(200, 50, 50),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Name = "emergencyBtn",
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            emergencyBtn.FlatAppearance.BorderColor = Color.FromArgb(255, 100, 100);
            emergencyBtn.FlatAppearance.BorderSize = 2;
            emergencyBtn.FlatAppearance.MouseOverBackColor = Color.FromArgb(220, 70, 70);
            emergencyBtn.Click += EmergencyStop_Click;
            controlPanel.Controls.Add(emergencyBtn);
        }

        private Button CreateFloorButton(string floorNum, string floorName, int x, Color color)
        {
            Button btn = new Button
            {
                Text = $"{floorNum}\n{floorName}",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Size = new Size(140, 90),
                Location = new Point(x, 5),
                BackColor = Color.FromArgb(20, 30, 50),
                ForeColor = color,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };
            btn.FlatAppearance.BorderColor = color;
            btn.FlatAppearance.BorderSize = 2;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 45, 70);
            return btn;
        }

        private Button CreateDoorButton(string symbol, string text, int x, int y)
        {
            Button btn = new Button
            {
                Text = $"{symbol}\n{text}",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Size = new Size(145, 45),
                Location = new Point(x, y),
                BackColor = Color.FromArgb(20, 30, 50),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(100, 150, 255);
            btn.FlatAppearance.BorderSize = 2;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 45, 70);
            return btn;
        }

        private void CreateLogPanel()
        {
            logPanel = new Panel
            {
                BackColor = Color.FromArgb(15, 25, 45),
                BorderStyle = BorderStyle.None,
                Name = "logPanel"
            };
            logPanel.Paint += (s, e) =>
            {
                e.Graphics.DrawRectangle(new Pen(Color.FromArgb(40, 60, 100), 2), 0, 0, logPanel.Width - 1, logPanel.Height - 1);
            };
            this.Controls.Add(logPanel);

            Label title = new Label
            {
                Text = "OPERATION LOG",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 150, 255),
                AutoSize = false,
                Size = new Size(420, 40),
                Location = new Point(0, 15),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            logPanel.Controls.Add(title);

            Panel buttonContainer = new Panel
            {
                Size = new Size(420, 45),
                Location = new Point(20, 60),
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            logPanel.Controls.Add(buttonContainer);

            viewLogBtn = CreateLogButton("VIEW LOG", 0, Color.FromArgb(100, 150, 255));
            viewLogBtn.Click += ViewLog_Click;
            buttonContainer.Controls.Add(viewLogBtn);

            clearLogBtn = CreateLogButton("CLEAR LOG", 135, Color.FromArgb(200, 50, 50));
            clearLogBtn.Click += ClearLog_Click;
            buttonContainer.Controls.Add(clearLogBtn);

            exportBtn = CreateLogButton("EXPORT", 270, Color.FromArgb(0, 200, 100));
            exportBtn.Click += Export_Click;
            buttonContainer.Controls.Add(exportBtn);

            logGrid = new DataGridView
            {
                Size = new Size(380, 420),
                Location = new Point(20, 115),
                BackgroundColor = Color.Black,
                ForeColor = Color.White,
                GridColor = Color.FromArgb(40, 60, 100),
                BorderStyle = BorderStyle.None,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Color.FromArgb(30, 45, 70),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    Padding = new Padding(5),
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                },
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Color.Black,
                    ForeColor = Color.White,
                    SelectionBackColor = Color.FromArgb(100, 150, 255),
                    SelectionForeColor = Color.White,
                    Font = new Font("Segoe UI", 8),
                    Padding = new Padding(3),
                    WrapMode = DataGridViewTriState.True
                },
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            logGrid.AutoGenerateColumns = false;
            logGrid.Columns.Clear();

            var colId = new DataGridViewTextBoxColumn
            {
                Name = "Id",
                DataPropertyName = "Id",
                HeaderText = "ID",
                Width = 60,
                MinimumWidth = 50,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
            };
            logGrid.Columns.Add(colId);

            var colDate = new DataGridViewTextBoxColumn
            {
                Name = "Date",
                DataPropertyName = "Date",
                HeaderText = "Date",
                Width = 110,
                MinimumWidth = 100,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            };
            logGrid.Columns.Add(colDate);

            var colTime = new DataGridViewTextBoxColumn
            {
                Name = "Time",
                DataPropertyName = "Time",
                HeaderText = "Time",
                Width = 90,
                MinimumWidth = 80,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            };
            logGrid.Columns.Add(colTime);

            var colAction = new DataGridViewTextBoxColumn
            {
                Name = "Action",
                DataPropertyName = "Action",
                HeaderText = "Action",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                MinimumWidth = 140,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleLeft, WrapMode = DataGridViewTriState.True }
            };
            logGrid.Columns.Add(colAction);
            logPanel.Controls.Add(logGrid);

            if (sessionLogTable != null)
            {
                logGrid.DataSource = sessionLogTable;
                ConfigureLogGridColumns();
            }
        }

        private Button CreateLogButton(string text, int x, Color color)
        {
            Button btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Size = new Size(125, 38),
                Location = new Point(x, 0),
                BackColor = Color.FromArgb(20, 30, 50),
                ForeColor = color,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = color;
            btn.FlatAppearance.BorderSize = 2;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 45, 70);
            return btn;
        }

        private void InitializeSessionLog()
        {
            sessionLogTable = new DataTable("SessionLog");
            sessionLogTable.Columns.Add("Id", typeof(int));
            sessionLogTable.Columns.Add("Date", typeof(string));
            sessionLogTable.Columns.Add("Time", typeof(string));
            sessionLogTable.Columns.Add("Action", typeof(string));
        }

        private void ConfigureLogGridColumns()
        {
            try
            {
                if (logGrid == null) return;
                if (logGrid.DataSource == null) return;
                if (logGrid.Columns == null || logGrid.Columns.Count == 0) return;

                logGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
                logGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
                logGrid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;

                if (logGrid.Columns.Contains("Id"))
                {
                    var col = logGrid.Columns["Id"];
                    if (col != null)
                    {
                        col.HeaderText = "ID";
                        col.Width = Math.Max(60, col.Width);
                        col.MinimumWidth = 50;
                        col.DisplayIndex = 0;
                        col.Resizable = DataGridViewTriState.False;
                        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                        if (col.HeaderCell != null)
                            col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                    }
                }

                if (logGrid.Columns.Contains("Date"))
                {
                    var col = logGrid.Columns["Date"];
                    if (col != null)
                    {
                        col.HeaderText = "Date";
                        col.Width = Math.Max(110, col.Width);
                        col.MinimumWidth = 100;
                        col.DisplayIndex = 1;
                        col.Resizable = DataGridViewTriState.False;
                        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                        if (col.HeaderCell != null)
                            col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                    }
                }

                if (logGrid.Columns.Contains("Time"))
                {
                    var col = logGrid.Columns["Time"];
                    if (col != null)
                    {
                        col.HeaderText = "Time";
                        col.Width = Math.Max(90, col.Width);
                        col.MinimumWidth = 80;
                        col.DisplayIndex = 2;
                        col.Resizable = DataGridViewTriState.False;
                        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                        if (col.HeaderCell != null)
                            col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                    }
                }

                if (logGrid.Columns.Contains("Action"))
                {
                    var col = logGrid.Columns["Action"];
                    if (col != null)
                    {
                        col.HeaderText = "Action";
                        col.DisplayIndex = 3;
                        col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                        col.MinimumWidth = 100;
                        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
                        if (col.HeaderCell != null)
                            col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                        col.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                    }
                }

                logGrid.Refresh();
                logGrid.Invalidate();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error configuring log columns: {ex.Message}");
            }
        }

        private void ControlPanelFloorPressed(int floor)
        {
            try
            {
                // PREVENT MULTIPLE REQUESTS WHILE MOVING
                if (isMoving)
                {
                    string floorName = floor == 0 ? "Ground" : "First";
                    MessageBox.Show($"Cannot request {floorName} floor!\nElevator is currently moving.",
                        "Elevator In Motion",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    OnElevatorAction?.Invoke($"Request denied: Elevator is moving");
                    return;
                }

                string targetFloorName = floor == 0 ? "Ground" : "First";
                OnElevatorAction?.Invoke($"Button pressed: {targetFloorName} floor");

                if (elevatorContext.CurrentFloor != floor)
                {
                    if (doorsOpen)
                    {
                        CloseDoors();
                        Timer delayTimer = new Timer { Interval = 1500 };
                        delayTimer.Tick += (s, e) =>
                        {
                            ((Timer)s).Stop();
                            ((Timer)s).Dispose();
                            MoveToFloor(floor);
                        };
                        delayTimer.Start();
                    }
                    else
                    {
                        MoveToFloor(floor);
                    }
                }
                else
                {
                    if (!doorsOpen)
                    {
                        elevatorContext.OpenDoors();
                        AnimateDoors(true);
                    }
                    OnElevatorAction?.Invoke($"Already at {targetFloorName} floor");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void MoveToFloor(int floor)
        {
            // Calculate target position - cabin should be INSIDE the floor structure
            if (floor == 0)
            {
                targetY = groundFloorY + (floorHeight - cabinHeight) / 2;
            }
            else
            {
                targetY = firstFloorY + (floorHeight - cabinHeight) / 2;
            }

            isMoving = true;
            animationTimer.Start();
            elevatorContext.RequestFloor(floor);

            if (statusLabel != null)
            {
                statusLabel.Text = "● MOVING";
                statusLabel.ForeColor = Color.FromArgb(255, 200, 0);
            }

            if (elevatorY > targetY)
            {
                directionLabel.Text = "Direction: UP ▲";
            }
            else
            {
                directionLabel.Text = "Direction: DOWN ▼";
            }

            directionIndicator.Invalidate();
            OnElevatorAction?.Invoke($"Moving to Floor {(floor == 0 ? "G" : "1")}");
        }

        private void OpenDoors()
        {
            try
            {
                if (!doorsOpen && !isMoving)
                {
                    OnElevatorAction?.Invoke("Opening doors");
                    elevatorContext.OpenDoors();
                    AnimateDoors(true);
                    autoCloseTimer.Start();
                }
                else if (isMoving)
                {
                    MessageBox.Show("Cannot open doors while elevator is moving!", "Warning",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CloseDoors()
        {
            try
            {
                if (doorsOpen)
                {
                    OnElevatorAction?.Invoke("Closing doors");
                    elevatorContext.CloseDoors();
                    AnimateDoors(false);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EmergencyStop_Click(object sender, EventArgs e)
        {
            animationTimer.Stop();
            isMoving = false;
            directionLabel.Text = "Direction: STOPPED ⚠";
            directionIndicator.Invalidate();
            OnElevatorAction?.Invoke("⚠ EMERGENCY STOP ACTIVATED");
            MessageBox.Show("Emergency stop activated!\nSystem halted.", "Emergency",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void ViewLog_Click(object sender, EventArgs e)
        {
            try
            {
                logGrid.DataSource = sessionLogTable;
                Application.DoEvents();
                ConfigureLogGridColumns();
                logGrid.Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading logs: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClearLog_Click(object sender, EventArgs e)
        {
            try
            {
                var result = MessageBox.Show("Clear this session's log?", "Confirm Clear",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    if (sessionLogTable != null)
                    {
                        sessionLogTable.Rows.Clear();
                        sessionLogTable.AcceptChanges();
                        sessionLogId = 1;
                        logGrid.DataSource = sessionLogTable;
                        ConfigureLogGridColumns();
                        logGrid.Refresh();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error clearing logs: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Export_Click(object sender, EventArgs e)
        {
            try
            {
                SaveFileDialog saveDialog = new SaveFileDialog
                {
                    Filter = "CSV files (*.csv)|*.csv",
                    FileName = $"ElevatorLog_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
                };

                if (saveDialog.ShowDialog() == DialogResult.OK)
                {
                    dbManager.ExportLogs(saveDialog.FileName);
                    MessageBox.Show("Log exported successfully!", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    OnElevatorAction?.Invoke("Log exported");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Export failed: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BgWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            e.Result = null;
        }

        private void BgWorker_Completed(object sender, RunWorkerCompletedEventArgs e)
        {
        }

        private void LogAction(string action)
        {
            try
            {
                if (sessionLogTable != null)
                {
                    DataRow row = sessionLogTable.NewRow();
                    row["Id"] = sessionLogId++;
                    row["Date"] = DateTime.Now.ToString("yyyy-MM-dd");
                    row["Time"] = DateTime.Now.ToString("HH:mm:ss");
                    row["Action"] = action;
                    sessionLogTable.Rows.Add(row);
                }

                try
                {
                    dbManager.AddLog(action);
                    dbManager.SaveChanges();
                }
                catch { }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Logging error: {ex.Message}");
            }
        }

        private void AnimationTimer_Tick(object sender, EventArgs e)
        {
            if (isMoving)
            {
                int speed = 4;

                if (elevatorY < targetY)
                {
                    elevatorY += speed;
                    if (elevatorY >= targetY)
                    {
                        elevatorY = targetY;
                        ArriveAtFloor();
                    }
                }
                else if (elevatorY > targetY)
                {
                    elevatorY -= speed;
                    if (elevatorY <= targetY)
                    {
                        elevatorY = targetY;
                        ArriveAtFloor();
                    }
                }

                elevatorCar.Location = new Point(elevatorCar.Location.X, elevatorY);
                elevatorCar.Invalidate();
                directionIndicator.Invalidate();
            }
        }

        private void ArriveAtFloor()
        {
            isMoving = false;
            animationTimer.Stop();
            directionLabel.Text = "Direction: IDLE";
            directionIndicator.Invalidate();

            if (elevatorY <= firstFloorY + (floorHeight - cabinHeight) / 2 + 10)
                elevatorContext.CurrentFloor = 1;
            else
                elevatorContext.CurrentFloor = 0;

            UpdateFloorDisplays();

            if (statusLabel != null)
            {
                statusLabel.Text = "● ARRIVED";
                statusLabel.ForeColor = Color.FromArgb(0, 255, 150);
            }

            Timer arrivalDelay = new Timer { Interval = 800 };
            arrivalDelay.Tick += (s, e) =>
            {
                ((Timer)s).Stop();
                ((Timer)s).Dispose();
                elevatorContext.OpenDoors();
                if (statusLabel != null)
                {
                    statusLabel.Text = "● DOORS OPENING";
                    statusLabel.ForeColor = Color.FromArgb(0, 255, 150);
                }
                AnimateDoors(true);
                OnElevatorAction?.Invoke($"Arrived at Floor {(elevatorContext.CurrentFloor == 0 ? "G" : "1")}");
                autoCloseTimer.Start();
            };
            arrivalDelay.Start();
        }

        private void AnimateDoors(bool open)
        {
            Timer doorTimer = new Timer { Interval = 25 };
            doorTimer.Tick += (s, e) =>
            {
                if (open)
                {
                    doorAnimationProgress += 4;

                    if (doorAnimationProgress >= 100)
                    {
                        doorAnimationProgress = 100;
                        doorsOpen = true;
                        doorsLabel.Text = "Doors: OPEN";
                        doorsLabel.ForeColor = Color.FromArgb(0, 255, 150);
                        if (statusLabel != null)
                        {
                            statusLabel.Text = "● DOORS OPEN";
                            statusLabel.ForeColor = Color.FromArgb(0, 255, 150);
                        }
                        ((Timer)s).Stop();
                        ((Timer)s).Dispose();
                    }
                }
                else
                {
                    doorAnimationProgress -= 4;

                    if (doorAnimationProgress <= 0)
                    {
                        doorAnimationProgress = 0;
                        doorsOpen = false;
                        doorsLabel.Text = "Doors: CLOSED";
                        doorsLabel.ForeColor = Color.White;
                        if (statusLabel != null)
                        {
                            statusLabel.Text = "● DOORS CLOSED";
                            statusLabel.ForeColor = Color.White;
                        }
                        ((Timer)s).Stop();
                        ((Timer)s).Dispose();
                        autoCloseTimer.Stop();
                    }
                }
                elevatorCar.Invalidate();
            };
            doorTimer.Start();
        }

        private void UpdateFloorDisplays()
        {
            string floorText = elevatorContext.CurrentFloor == 0 ? "G" : "1";
            controlPanelDisplay.Text = floorText;
        }

        private void ElevatorShaft_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }

        private void ElevatorCar_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int carWidth = elevatorCar.Width;
            int carHeight = elevatorCar.Height;

            // Main cabin body - darker base
            using (SolidBrush baseBrush = new SolidBrush(Color.FromArgb(25, 35, 50)))
            {
                g.FillRectangle(baseBrush, 0, 0, carWidth, carHeight);
            }

            // Cyan/Blue gradient overlay for modern look
            using (LinearGradientBrush bodyBrush = new LinearGradientBrush(
                new Rectangle(0, 0, carWidth, carHeight),
                Color.FromArgb(80, 0, 180, 220),
                Color.FromArgb(120, 0, 120, 180),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(bodyBrush, 0, 0, carWidth, carHeight);
            }

            // Outer frame - bright cyan
            using (Pen outerPen = new Pen(Color.FromArgb(0, 200, 255), 4))
            {
                g.DrawRectangle(outerPen, 2, 2, carWidth - 4, carHeight - 4);
            }

            // Inner decorative lines
            using (Pen innerPen = new Pen(Color.FromArgb(0, 150, 200), 2))
            {
                g.DrawRectangle(innerPen, 8, 8, carWidth - 16, carHeight - 16);
            }

            // Geometric X pattern in center
            int centerX = carWidth / 2;
            int centerY = carHeight / 2;
            int xSize = Math.Min(carWidth, carHeight) / 3;

            using (Pen xPen = new Pen(Color.FromArgb(0, 220, 255), 3))
            {
                g.DrawLine(xPen, centerX - xSize, centerY - xSize, centerX + xSize, centerY + xSize);
                g.DrawLine(xPen, centerX + xSize, centerY - xSize, centerX - xSize, centerY + xSize);

                Point[] diamond = new Point[]
                {
                    new Point(centerX, centerY - xSize - 10),
                    new Point(centerX + xSize + 10, centerY),
                    new Point(centerX, centerY + xSize + 10),
                    new Point(centerX - xSize - 10, centerY)
                };
                using (Pen diamondPen = new Pen(Color.FromArgb(0, 180, 220), 2))
                {
                    g.DrawPolygon(diamondPen, diamond);
                }
            }

            // Door background (dark area)
            int doorAreaWidth = carWidth - 30;
            int doorAreaHeight = carHeight - 30;
            using (SolidBrush doorBg = new SolidBrush(Color.FromArgb(10, 15, 25)))
            {
                g.FillRectangle(doorBg, 15, 15, doorAreaWidth, doorAreaHeight);
            }

            // Animated doors with cyan tint
            int maxDoorWidth = doorAreaWidth / 2;
            int doorOffset = (int)(maxDoorWidth * (doorAnimationProgress / 100.0));
            int leftDoorWidth = Math.Max(1, maxDoorWidth - doorOffset);
            int rightDoorWidth = Math.Max(1, maxDoorWidth - doorOffset);

            // Left door
            if (leftDoorWidth > 1)
            {
                using (LinearGradientBrush leftDoorBrush = new LinearGradientBrush(
                    new Rectangle(15, 15, leftDoorWidth, doorAreaHeight),
                    Color.FromArgb(40, 0, 140, 180),
                    Color.FromArgb(60, 0, 100, 140),
                    LinearGradientMode.Horizontal))
                {
                    g.FillRectangle(leftDoorBrush, 15, 15, leftDoorWidth, doorAreaHeight);
                }

                using (Pen panelPen = new Pen(Color.FromArgb(0, 180, 220), 2))
                {
                    for (int i = 1; i <= 3; i++)
                    {
                        int x = 15 + (i * (leftDoorWidth / 4));
                        if (x > 15 && x < 15 + leftDoorWidth - 5)
                        {
                            g.DrawLine(panelPen, x, 20, x, 15 + doorAreaHeight - 5);
                        }
                    }
                }
            }

            // Right door
            int rightDoorX = 15 + maxDoorWidth + doorOffset;
            if (rightDoorWidth > 1)
            {
                using (LinearGradientBrush rightDoorBrush = new LinearGradientBrush(
                    new Rectangle(rightDoorX, 15, rightDoorWidth, doorAreaHeight),
                    Color.FromArgb(60, 0, 100, 140),
                    Color.FromArgb(40, 0, 140, 180),
                    LinearGradientMode.Horizontal))
                {
                    g.FillRectangle(rightDoorBrush, rightDoorX, 15, rightDoorWidth, doorAreaHeight);
                }

                using (Pen panelPen = new Pen(Color.FromArgb(0, 180, 220), 2))
                {
                    for (int i = 1; i <= 3; i++)
                    {
                        int x = rightDoorX + (i * (rightDoorWidth / 4));
                        if (x > rightDoorX && x < rightDoorX + rightDoorWidth - 5)
                        {
                            g.DrawLine(panelPen, x, 20, x, 15 + doorAreaHeight - 5);
                        }
                    }
                }
            }

            // Status indicator light at top
            int lightX = carWidth / 2 - 6;
            int lightY = 5;
            int lightSize = 12;

            Color lightColor;
            if (doorsOpen && doorAnimationProgress >= 95)
            {
                lightColor = Color.FromArgb(0, 255, 150);
            }
            else if (isMoving)
            {
                lightColor = Color.FromArgb(255, 200, 0);
            }
            else
            {
                lightColor = Color.FromArgb(0, 180, 220);
            }

            using (SolidBrush lightBrush = new SolidBrush(lightColor))
            {
                g.FillEllipse(lightBrush, lightX, lightY, lightSize, lightSize);
            }

            using (Pen glowPen = new Pen(lightColor, 2))
            {
                g.DrawEllipse(glowPen, lightX - 3, lightY - 3, lightSize + 6, lightSize + 6);
            }

            // Accent lines on sides
            using (Pen accentPen = new Pen(Color.FromArgb(0, 200, 255), 2))
            {
                g.DrawLine(accentPen, 5, 20, 5, carHeight - 20);
                g.DrawLine(accentPen, carWidth - 5, 20, carWidth - 5, carHeight - 20);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            animationTimer?.Stop();
            animationTimer?.Dispose();
            autoCloseTimer?.Stop();
            autoCloseTimer?.Dispose();
            bgWorker?.Dispose();
            base.OnFormClosing(e);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            if (elevatorContext != null)
            {
                elevatorContext.CurrentFloor = 0;
            }
            UpdateFloorDisplays();

            if (shaftArea != null && elevatorCar != null)
            {
                ResizeElevatorShaft();
            }
        }

        private void SetDoubleBuffered(Control control)
        {
            if (SystemInformation.TerminalServerSession)
                return;

            System.Reflection.PropertyInfo prop = typeof(Control).GetProperty(
                "DoubleBuffered",
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance);

            prop?.SetValue(control, true, null);
        }

        private void AutoCloseTimer_Tick(object sender, EventArgs e)
        {
            if (doorsOpen && !isMoving)
            {
                autoCloseTimer.Stop();
                CloseDoors();
            }
        }
    }
}