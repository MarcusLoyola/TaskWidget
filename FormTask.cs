using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

namespace TaskWidget;

public partial class FormTask : Form
{
    private Label timeLabel;
    private Label btnClose;
    private Label btnMinimize;
    private Label btnUndo;
    private Label btnRedo;
    private ContextMenuStrip contextMenu;
    
    // Task List components
    private TextBox taskInput;
    private FlowLayoutPanel taskPanel;
    private Button btnPending;
    private Button btnCompleted;
    private bool showingCompleted = false;
    private bool isMinimized = false;

    // Data
    private List<TaskItem> tasks = new();
    private string dataFilePath;
    private string configFilePath;
    private Dictionary<string, bool> groupExpandedState = new();

    // Undo/Redo State
    private Stack<string> undoStack = new();
    private Stack<string> redoStack = new();
    private bool isRestoring = false;

    // For moving the borderless window
    private bool isDragging = false;
    private Point lastCursor;
    private Point lastForm;

    public FormTask()
    {
        InitializeComponent();
        
        string userFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        dataFilePath = Path.Combine(userFolder, "clock_tasks.json");
        configFilePath = Path.Combine(userFolder, "taskwidget_config.json");
        this.StartPosition = FormStartPosition.CenterScreen; // Default, can be overridden by LoadConfig
        LoadTasks();
        LoadConfig();

        SetupUI();
    }

    private void SetupUI()
    {
        this.FormBorderStyle = FormBorderStyle.None;
        this.TopMost = true;
        this.Size = new Size(350, 600);
        
        this.BackColor = Color.FromArgb(173, 216, 230); // LightBlue
        this.Opacity = 0.85;

        // --- Title Section ---
        timeLabel = new Label
        {
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = Color.DarkSlateGray,
            Bounds = new Rectangle(15, 10, this.Width - 110, 30),
            BackColor = Color.Transparent
        };

        // Window Controls
        btnClose = new Label
        {
            Text = "✕",
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            ForeColor = Color.DarkSlateGray,
            Bounds = new Rectangle(this.Width - 25, 17, 15, 15),
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand
        };
        btnClose.Click += (s, e) => {
            if (MessageBox.Show("Deseja realmente fechar as tarefas?", "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                Application.Exit();
        };
        btnClose.MouseEnter += (s, e) => btnClose.ForeColor = Color.IndianRed;
        btnClose.MouseLeave += (s, e) => btnClose.ForeColor = Color.DarkSlateGray;

        btnMinimize = new Label
        {
            Text = "–",
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            ForeColor = Color.DarkSlateGray,
            Bounds = new Rectangle(this.Width - 45, 17, 15, 15),
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand
        };
        btnMinimize.Click += BtnMinimize_Click;
        btnMinimize.MouseEnter += (s, e) => btnMinimize.ForeColor = Color.SteelBlue;
        btnMinimize.MouseLeave += (s, e) => btnMinimize.ForeColor = Color.DarkSlateGray;

        btnRedo = new Label
        {
            Text = "↷",
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.Gray,
            Bounds = new Rectangle(this.Width - 65, 15, 18, 18),
            BackColor = Color.Transparent,
            Cursor = Cursors.Default
        };
        btnRedo.Click += (s, e) => Redo();
        
        btnUndo = new Label
        {
            Text = "↶",
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.Gray,
            Bounds = new Rectangle(this.Width - 85, 15, 18, 18),
            BackColor = Color.Transparent,
            Cursor = Cursors.Default
        };
        btnUndo.Click += (s, e) => Undo();

        this.Controls.Add(timeLabel);
        this.Controls.Add(btnClose);
        this.Controls.Add(btnMinimize);
        this.Controls.Add(btnRedo);
        this.Controls.Add(btnUndo);

        // --- Task Input ---
        taskInput = new TextBox
        {
            Bounds = new Rectangle(20, 50, this.Width - 40, 30),
            Font = new Font("Segoe UI", 8.5F),
            BackColor = Color.FromArgb(200, 240, 255),
            BorderStyle = BorderStyle.FixedSingle,
            ForeColor = Color.DarkSlateGray,
            Text = "Adicionar nova tarefa..."
        };
        taskInput.GotFocus += (s, e) => { if (taskInput.Text == "Adicionar nova tarefa...") taskInput.Text = ""; };
        taskInput.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(taskInput.Text)) taskInput.Text = "Adicionar nova tarefa..."; };
        taskInput.KeyDown += TaskInput_KeyDown;
        this.Controls.Add(taskInput);

        // --- Tabs ---
        btnPending = new Button
        {
            Text = "Pendentes",
            Bounds = new Rectangle(20, 90, (this.Width - 50) / 2, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.SteelBlue,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 7F, FontStyle.Bold)
        };
        btnPending.FlatAppearance.BorderSize = 0;
        btnPending.Click += (s, e) => { showingCompleted = false; UpdateTabStyles(); RenderTasks(); };
        
        btnCompleted = new Button
        {
            Text = "Concluídas",
            Bounds = new Rectangle(30 + ((this.Width - 50) / 2), 90, (this.Width - 50) / 2, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.LightSteelBlue,
            ForeColor = Color.DarkSlateGray,
            Font = new Font("Segoe UI", 7F, FontStyle.Regular)
        };
        btnCompleted.FlatAppearance.BorderSize = 0;
        btnCompleted.Click += (s, e) => { showingCompleted = true; UpdateTabStyles(); RenderTasks(); };

        this.Controls.Add(btnPending);
        this.Controls.Add(btnCompleted);

        // --- Task List Panel ---
        taskPanel = new FlowLayoutPanel
        {
            Bounds = new Rectangle(20, 130, this.Width - 40, this.Height - 150),
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            AllowDrop = true
        };
        this.Controls.Add(taskPanel);

        UpdateTitle();
        UpdateUndoRedoButtons();
        RenderTasks();

        // Mouse Drag Events for Form (Not for tasks anymore)
        AttachDrag(this);
        AttachDrag(timeLabel);

        contextMenu = new ContextMenuStrip();
        ToolStripMenuItem opacityMenu = new ToolStripMenuItem("Transparência");
        int[] opacities = { 40, 60, 80, 85, 95, 100 };
        foreach (int op in opacities)
        {
            var item = new ToolStripMenuItem($"{op}%");
            item.Tag = op;
            item.Click += OpacityItem_Click;
            if (op == 85) item.Checked = true;
            opacityMenu.DropDownItems.Add(item);
        }
        
        contextMenu.Items.Add(opacityMenu);
        this.ContextMenuStrip = contextMenu;
        timeLabel.ContextMenuStrip = contextMenu;
        
        this.Load += Form1_Load;
        this.Paint += Form1_Paint;
    }

    private void SaveSnapshot()
    {
        if (isRestoring) return;
        string json = JsonSerializer.Serialize(tasks);
        undoStack.Push(json);
        redoStack.Clear();
        UpdateUndoRedoButtons();
    }

    private void Undo()
    {
        if (undoStack.Count > 0)
        {
            isRestoring = true;
            string currentJson = JsonSerializer.Serialize(tasks);
            redoStack.Push(currentJson);
            
            string prevJson = undoStack.Pop();
            tasks = JsonSerializer.Deserialize<List<TaskItem>>(prevJson) ?? new();
            SaveTasks();
            RenderTasks();
            UpdateTitle();
            UpdateUndoRedoButtons();
            isRestoring = false;
        }
    }

    private void Redo()
    {
        if (redoStack.Count > 0)
        {
            isRestoring = true;
            string currentJson = JsonSerializer.Serialize(tasks);
            undoStack.Push(currentJson);
            
            string nextJson = redoStack.Pop();
            tasks = JsonSerializer.Deserialize<List<TaskItem>>(nextJson) ?? new();
            SaveTasks();
            RenderTasks();
            UpdateTitle();
            UpdateUndoRedoButtons();
            isRestoring = false;
        }
    }

    private void UpdateUndoRedoButtons()
    {
        if (undoStack.Count > 0)
        {
            btnUndo.ForeColor = Color.DarkSlateGray;
            btnUndo.Cursor = Cursors.Hand;
        }
        else
        {
            btnUndo.ForeColor = Color.Gray;
            btnUndo.Cursor = Cursors.Default;
        }

        if (redoStack.Count > 0)
        {
            btnRedo.ForeColor = Color.DarkSlateGray;
            btnRedo.Cursor = Cursors.Hand;
        }
        else
        {
            btnRedo.ForeColor = Color.Gray;
            btnRedo.Cursor = Cursors.Default;
        }
    }

    private void BtnMinimize_Click(object sender, EventArgs e)
    {
        isMinimized = !isMinimized;
        this.Height = isMinimized ? 50 : 600;
        SetRoundedRegion();
        this.Invalidate();
    }

    private void AttachDrag(Control ctrl)
    {
        ctrl.MouseDown += Form1_MouseDown;
        ctrl.MouseMove += Form1_MouseMove;
        ctrl.MouseUp += Form1_MouseUp;
    }

    private void UpdateTabStyles()
    {
        btnCompleted.BackColor = showingCompleted ? Color.SteelBlue : Color.LightSteelBlue;
        btnCompleted.ForeColor = showingCompleted ? Color.White : Color.DarkSlateGray;
        btnCompleted.Font = new Font("Segoe UI", 7F, showingCompleted ? FontStyle.Bold : FontStyle.Regular);
        
        btnPending.BackColor = showingCompleted ? Color.LightSteelBlue : Color.SteelBlue;
        btnPending.ForeColor = showingCompleted ? Color.DarkSlateGray : Color.White;
        btnPending.Font = new Font("Segoe UI", 7F, showingCompleted ? FontStyle.Regular : FontStyle.Bold);
    }

    private void TaskInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            string inputText = taskInput.Text.Trim();
            if (!string.IsNullOrEmpty(inputText) && inputText != "Adicionar nova tarefa...")
            {
                SaveSnapshot(); // Snapshot before add
                string group = "Geral";
                string text = inputText;

                int hashIndex = inputText.IndexOf('#');
                if (hashIndex > 0)
                {
                    group = inputText.Substring(0, hashIndex).Trim();
                    text = inputText.Substring(hashIndex + 1).Trim();
                }
                else if (hashIndex == 0)
                {
                    text = inputText.Substring(1).Trim();
                }

                if (!string.IsNullOrEmpty(text))
                {
                    string finalGroup = string.IsNullOrEmpty(group) ? "Geral" : group;
                    tasks.Add(new TaskItem { GroupName = finalGroup, Text = text, CreatedAt = DateTime.Now });
                    SaveTasks();
                    taskInput.Text = "";
                    showingCompleted = false;
                    UpdateTabStyles();
                    UpdateTitle();
                    RenderTasks();
                }
            }
        }
    }

    private void UpdateTitle()
    {
        int pendingCount = tasks.Count(t => !t.IsCompleted);
        timeLabel.Text = $"Tarefas - [{pendingCount}] tarefas pendentes";
    }

    private void ApplyEdit(TaskItem task, string inputText)
    {
        if (string.IsNullOrWhiteSpace(inputText)) return;
        
        string group = task.GroupName;
        string text = inputText.Trim();

        int hashIndex = text.IndexOf('#');
        if (hashIndex > 0)
        {
            group = text.Substring(0, hashIndex).Trim();
            text = text.Substring(hashIndex + 1).Trim();
        }
        else if (hashIndex == 0)
        {
            group = "Geral";
            text = text.Substring(1).Trim();
        }

        if (string.IsNullOrEmpty(group)) group = "Geral";

        if (!string.IsNullOrEmpty(text))
        {
            task.GroupName = group;
            task.Text = text;
        }
    }

    private void RenderTasks()
    {
        taskPanel.SuspendLayout();
        taskPanel.Controls.Clear();

        var filteredTasks = tasks.Where(t => t.IsCompleted == showingCompleted).OrderBy(t => t.CreatedAt).ToList();
        var groupedTasks = filteredTasks.GroupBy(t => t.GroupName).OrderBy(g => g.Key).ToList();

        foreach (var group in groupedTasks)
        {
            string groupName = group.Key;
            
            if (!groupExpandedState.ContainsKey(groupName))
                groupExpandedState[groupName] = true;

            bool isExpanded = groupExpandedState[groupName];

            // --- Group Header ---
            Button btnGroup = new Button
            {
                Text = (isExpanded ? "▼ " : "▶ ") + groupName,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                Width = taskPanel.Width - 25,
                Height = 30,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(100, 200, 230, 255),
                ForeColor = Color.DarkSlateBlue,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 0, 0, 5),
                Cursor = Cursors.Hand,
                AllowDrop = true
            };
            btnGroup.FlatAppearance.BorderSize = 0;
            
            // Allow Drop
            btnGroup.DragEnter += (s, e) => {
                if (e.Data.GetDataPresent(DataFormats.StringFormat))
                    e.Effect = DragDropEffects.Move;
                else
                    e.Effect = DragDropEffects.None;
            };

            btnGroup.DragDrop += (s, e) => {
                string taskId = e.Data.GetData(DataFormats.StringFormat) as string;
                if (!string.IsNullOrEmpty(taskId))
                {
                    var draggedTask = tasks.FirstOrDefault(x => x.Id == taskId);
                    if (draggedTask != null && draggedTask.GroupName != groupName)
                    {
                        SaveSnapshot(); // Snapshot before drag/drop
                        draggedTask.GroupName = groupName;
                        
                        // Also auto-expand target group
                        groupExpandedState[groupName] = true;
                        
                        SaveTasks();
                        RenderTasks();
                    }
                }
            };

            btnGroup.Click += (s, e) => {
                groupExpandedState[groupName] = !groupExpandedState[groupName];
                RenderTasks();
            };
            taskPanel.Controls.Add(btnGroup);

            // --- Group Items ---
            if (isExpanded)
            {
                foreach (var task in group)
                {
                    Panel pnl = new Panel
                    {
                        Width = taskPanel.Width - 25,
                        Height = 30,
                        BackColor = Color.FromArgb(120, 255, 255, 255),
                        Margin = new Padding(0, 0, 0, 5),
                        Cursor = Cursors.Default
                    };

                    Label lblDrag = new Label
                    {
                        Text = "⋮⋮",
                        Font = new Font("Segoe UI", 8F),
                        ForeColor = Color.Gray,
                        Bounds = new Rectangle(5, 5, 15, 20),
                        AutoSize = false,
                        TextAlign = ContentAlignment.MiddleCenter,
                        Cursor = Cursors.SizeAll
                    };
                    lblDrag.MouseDown += (s, e) => {
                        if (e.Button == MouseButtons.Left)
                        {
                            lblDrag.DoDragDrop(task.Id, DragDropEffects.Move);
                        }
                    };

                    TextBox editBox = new TextBox
                    {
                        Text = task.Text,
                        Font = new Font("Segoe UI", 7F),
                        Bounds = new Rectangle(25, 5, pnl.Width - 75, 20),
                        Visible = false
                    };

                    CheckBox chk = new CheckBox
                    {
                        Text = task.Text,
                        Font = new Font("Segoe UI", 7F, showingCompleted ? FontStyle.Strikeout : FontStyle.Regular),
                        ForeColor = Color.DarkSlateGray,
                        Checked = task.IsCompleted,
                        AutoSize = false,
                        Bounds = new Rectangle(25, 5, pnl.Width - 75, 20),
                        AutoEllipsis = true
                    };
                    
                    pnl.Controls.Add(lblDrag);
                    
                    chk.Click += (s, e) => 
                    {
                        SaveSnapshot(); // Snapshot before completion change
                        task.IsCompleted = chk.Checked;
                        SaveTasks();
                        UpdateTitle();
                        RenderTasks();
                    };

                    Button btnDelete = new Button
                    {
                        Text = "❌",
                        Font = new Font("Segoe UI", 6F),
                        Bounds = new Rectangle(pnl.Width - 25, 5, 20, 20),
                        FlatStyle = FlatStyle.Flat,
                        BackColor = Color.Transparent,
                        ForeColor = Color.IndianRed,
                        Cursor = Cursors.Hand
                    };
                    btnDelete.FlatAppearance.BorderSize = 0;
                    btnDelete.Click += (s, e) =>
                    {
                        SaveSnapshot(); // Snapshot before delete
                        tasks.Remove(task);
                        SaveTasks();
                        UpdateTitle();
                        RenderTasks();
                    };

                    pnl.Controls.Add(chk);
                    pnl.Controls.Add(btnDelete);

                    if (!task.IsCompleted)
                    {
                        Button btnEdit = new Button
                        {
                            Text = "✏️",
                            Font = new Font("Segoe UI", 6F),
                            Bounds = new Rectangle(pnl.Width - 45, 5, 20, 20),
                            FlatStyle = FlatStyle.Flat,
                            BackColor = Color.Transparent,
                            ForeColor = Color.SteelBlue,
                            Cursor = Cursors.Hand
                        };
                        btnEdit.FlatAppearance.BorderSize = 0;
                        
                        btnEdit.Click += (s, e) => 
                        {
                            chk.Visible = false;
                            btnEdit.Visible = false;
                            editBox.Visible = true;
                            editBox.Focus();
                        };

                        editBox.KeyDown += (s, e) => 
                        {
                            if (e.KeyCode == Keys.Enter)
                            {
                                e.SuppressKeyPress = true;
                                SaveSnapshot(); // Snapshot before edit
                                ApplyEdit(task, editBox.Text);
                                SaveTasks();
                                RenderTasks();
                            }
                            else if (e.KeyCode == Keys.Escape)
                            {
                                e.SuppressKeyPress = true;
                                RenderTasks();
                            }
                        };

                        editBox.LostFocus += (s, e) => {
                            if (task.Text != editBox.Text || editBox.Text.Contains("#")) {
                                SaveSnapshot(); // Snapshot before edit on lost focus
                                ApplyEdit(task, editBox.Text);
                                SaveTasks();
                            }
                            RenderTasks();
                        };

                        pnl.Controls.Add(btnEdit);
                        pnl.Controls.Add(editBox);
                    }

                    taskPanel.Controls.Add(pnl);
                }
            }
        }

        if (filteredTasks.Count == 0)
        {
            Label lblEmpty = new Label
            {
                Text = showingCompleted ? "Nenhuma tarefa concluída." : "Nenhuma tarefa pendente.",
                AutoSize = false,
                Width = taskPanel.Width - 20,
                Height = 30,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.SlateGray,
                Font = new Font("Segoe UI", 7F, FontStyle.Italic)
            };
            taskPanel.Controls.Add(lblEmpty);
        }

        taskPanel.ResumeLayout();
    }

    private void LoadTasks()
    {
        try
        {
            if (File.Exists(dataFilePath))
            {
                string json = File.ReadAllText(dataFilePath);
                tasks = JsonSerializer.Deserialize<List<TaskItem>>(json) ?? new List<TaskItem>();
                
                foreach(var t in tasks)
                {
                    if (string.IsNullOrEmpty(t.GroupName))
                        t.GroupName = "Geral";
                }
            }
        }
        catch { tasks = new List<TaskItem>(); }
    }

    private void SaveTasks()
    {
        try
        {
            string json = JsonSerializer.Serialize(tasks);
            File.WriteAllText(dataFilePath, json);
        }
        catch { }
    }

    private void LoadConfig()
    {
        try
        {
            if (File.Exists(configFilePath))
            {
                string json = File.ReadAllText(configFilePath);
                var config = JsonSerializer.Deserialize<AppConfig>(json);
                if (config != null && config.X != -1 && config.Y != -1)
                {
                    this.StartPosition = FormStartPosition.Manual;
                    this.Location = new Point(config.X, config.Y);
                }
            }
        }
        catch { }
    }

    private void SaveConfig()
    {
        try
        {
            var config = new AppConfig { X = this.Location.X, Y = this.Location.Y };
            string json = JsonSerializer.Serialize(config);
            File.WriteAllText(configFilePath, json);
        }
        catch { }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        SaveConfig();
        base.OnFormClosing(e);
    }

    private void Form1_Load(object sender, EventArgs e)
    {
        this.TopMost = true;
        SetRoundedRegion();
    }
    
    private void SetRoundedRegion()
    {
        GraphicsPath path = new GraphicsPath();
        int radius = 20;
        path.AddArc(0, 0, radius, radius, 180, 90);
        path.AddArc(this.Width - radius, 0, radius, radius, 270, 90);
        path.AddArc(this.Width - radius, this.Height - radius, radius, radius, 0, 90);
        path.AddArc(0, this.Height - radius, radius, radius, 90, 90);
        path.CloseAllFigures();
        this.Region = new Region(path);
    }

    private void Form1_Paint(object sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        int radius = 20;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(0, 0, radius, radius, 180, 90);
        path.AddArc(this.Width - radius - 1, 0, radius, radius, 270, 90);
        path.AddArc(this.Width - radius - 1, this.Height - radius - 1, radius, radius, 0, 90);
        path.AddArc(0, this.Height - radius - 1, radius, radius, 90, 90);
        path.CloseAllFigures();
        
        using (Pen pen = new Pen(Color.FromArgb(150, 255, 255, 255), 2))
        {
            e.Graphics.DrawPath(pen, path);
        }
    }

    private void OpacityItem_Click(object sender, EventArgs e)
    {
        if (sender is ToolStripMenuItem item && item.Tag is int opacity)
        {
            this.Opacity = opacity / 100.0;
            foreach (ToolStripMenuItem dropDownItem in ((ToolStripMenuItem)contextMenu.Items[0]).DropDownItems)
                dropDownItem.Checked = false;
            item.Checked = true;
        }
    }

    private void Form1_MouseDown(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            isDragging = true;
            lastCursor = Cursor.Position;
            lastForm = this.Location;
        }
    }

    private void Form1_MouseMove(object sender, MouseEventArgs e)
    {
        if (isDragging)
        {
            int dx = Cursor.Position.X - lastCursor.X;
            int dy = Cursor.Position.Y - lastCursor.Y;
            this.Location = new Point(lastForm.X + dx, lastForm.Y + dy);
        }
    }

    private void Form1_MouseUp(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            isDragging = false;
        }
    }
}
