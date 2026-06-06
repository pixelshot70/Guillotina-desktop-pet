using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace GuillotinaPet
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public class PetPictureBox : PictureBox
    {
        protected override void OnPaint(PaintEventArgs pe)
        {
            pe.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            pe.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
            pe.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            base.OnPaint(pe);
        }
    }

    public class MainForm : Form
    {
        private PetPictureBox petImage;
        private ContextMenuStrip contextMenu;
        private Image idleGif;
        private Timer topMostTimer; 
        
        private bool isDragging = false;
        private Point dragCursorPoint;
        private Point dragFormPoint;

        public int baseSize = 150; 

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOACTIVATE = 0x0010;

        public MainForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            
            Color chromaKey = Color.Fuchsia;
            this.BackColor = chromaKey;
            this.TransparencyKey = chromaKey; 
            this.ShowInTaskbar = false; 
            this.TopMost = true;

            try {
                var assembly = Assembly.GetExecutingAssembly();
                Stream resStream = assembly.GetManifestResourceStream("Guillotina_Idle.gif");
                
                if (resStream != null) {
                    MemoryStream ms = new MemoryStream();
                    resStream.CopyTo(ms);
                    idleGif = Image.FromStream(ms);
                } else {
                    MessageBox.Show("Guillotina_Idle.gif is not embedded in the .exe!", "Error");
                }
            } catch (Exception ex) {
                MessageBox.Show("Error loading embedded GIF:\n" + ex.Message, "Error");
            }
            // ------------------------------------

            petImage = new PetPictureBox();
            petImage.Dock = DockStyle.Fill;
            petImage.SizeMode = PictureBoxSizeMode.Zoom;
            petImage.BackColor = Color.Transparent; 
            if (idleGif != null) petImage.Image = idleGif;

            petImage.MouseDown += Pet_MouseDown;
            petImage.MouseMove += Pet_MouseMove;
            petImage.MouseUp += Pet_MouseUp;

            this.Controls.Add(petImage);

            contextMenu = new ContextMenuStrip();
            ToolStripMenuItem settingsItem = new ToolStripMenuItem("Settings");
            settingsItem.Click += SettingsItem_Click;
            
            ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += (s, e) => Application.Exit();
            
            contextMenu.Items.Add(settingsItem);
            contextMenu.Items.Add(exitItem);
            petImage.ContextMenuStrip = contextMenu;

            topMostTimer = new Timer();
            topMostTimer.Interval = 250; 
            topMostTimer.Tick += TopMostTimer_Tick;
            topMostTimer.Start();

            if (idleGif != null) 
            {
                UpdatePetSizeAndPosition(idleGif);
            }
            else 
            {
                this.Size = new Size(baseSize, baseSize);
            }
        }

        private void TopMostTimer_Tick(object sender, EventArgs e)
        {
            SetWindowPos(this.Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        public void UpdateBaseSize(int newSize)
        {
            baseSize = newSize;
            if (petImage.Image != null)
            {
                UpdatePetSizeAndPosition(petImage.Image);
            }
        }

        private void UpdatePetSizeAndPosition(Image currentGif)
        {
            if (idleGif == null || currentGif == null) return;

            Point bottomCenter = new Point(this.Location.X + this.Width / 2, this.Location.Y + this.Height);
            float scale = (float)baseSize / idleGif.Width;
            
            int newWidth = (int)(currentGif.Width * scale);
            int newHeight = (int)(currentGif.Height * scale);

            this.Size = new Size(newWidth, newHeight);
            this.Location = new Point(bottomCenter.X - newWidth / 2, bottomCenter.Y - newHeight);
        }

        private void Pet_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isDragging = true;
                dragCursorPoint = Cursor.Position;
                dragFormPoint = this.Location;
            }
        }

        private void Pet_MouseMove(object sender, MouseEventArgs e)
        {
            if (isDragging)
            {
                Point dif = Point.Subtract(Cursor.Position, new Size(dragCursorPoint));
                this.Location = Point.Add(dragFormPoint, new Size(dif));
            }
        }

        private void Pet_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isDragging = false;
            }
        }

        private void SettingsItem_Click(object sender, EventArgs e)
        {
            SettingsForm sf = new SettingsForm(this);
            sf.Show();
        }
    }

    public class SettingsForm : Form
    {
        private MainForm petForm;
        private TrackBar sizeSlider;

        public SettingsForm(MainForm form)
        {
            this.petForm = form;
            this.Text = "Settings";
            this.Size = new Size(300, 150);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.TopMost = true;

            Label lbl = new Label();
            lbl.Text = "Guillotina Size:";
            lbl.Location = new Point(10, 20);
            lbl.AutoSize = true;

            sizeSlider = new TrackBar();
            sizeSlider.Location = new Point(10, 40);
            sizeSlider.Width = 250;
            sizeSlider.Minimum = 50;
            sizeSlider.Maximum = 500;
            sizeSlider.Value = petForm.baseSize;
            sizeSlider.TickFrequency = 25;
            sizeSlider.Scroll += SizeSlider_Scroll;

            this.Controls.Add(lbl);
            this.Controls.Add(sizeSlider);
        }

        private void SizeSlider_Scroll(object sender, EventArgs e)
        {
            petForm.UpdateBaseSize(sizeSlider.Value);
        }
    }
}