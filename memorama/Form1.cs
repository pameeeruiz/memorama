using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace memorama
{
    public partial class Form1 : Form
    {
        // Configuración 6x6
        private readonly int rows = 6;
        private readonly int cols = 6;
        private int totalPairs => (rows * cols) / 2;

        // Estado del juego
        private List<PictureBox> cards;
        private List<Image> frontIcons;
        private Image backIcon;
        private Timer flipBackTimer;
        private PictureBox firstClicked;
        private PictureBox secondClicked;
        private int matchesFound;
        private int attempts;
        private Random rng;

        public Form1()
        {
            InitializeComponent();
            rng = new Random();
            flipBackTimer = new Timer { Interval = 800 };
            flipBackTimer.Tick += FlipBackTimer_Tick;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Recolectar PictureBox (recursivamente) y comprobar cantidad
            cards = GetAllControls<PictureBox>(this).OrderBy(pb => pb.Name).ToList();

            if (cards.Count != rows * cols)
            {
                MessageBox.Show($"Se esperan {rows * cols} PictureBox para una matriz {rows}x{cols}. Se han detectado {cards.Count}. Coloca exactamente {rows * cols} PictureBox en el formulario.", "Memorama", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Asegurar eventos del botón creado en diseñador
            btnRestart.Click -= BtnRestart_Click;
            btnRestart.Click += BtnRestart_Click;

            SetupGame();
        }

        private void SetupGame()
        {
            // Reset
            firstClicked = null;
            secondClicked = null;
            matchesFound = 0;
            attempts = 0;
            UpdateScoreLabel();

            // Crear iconos frontales (pares) y reverso
            frontIcons = new List<Image>();
            for (int id = 1; id <= totalPairs; id++)
            {
                frontIcons.Add(CreateIconImage(90, 90, id));
            }
            backIcon = CreateBackIcon(90, 90);

            // Crear lista de ids duplicados y barajar
            var ids = new List<int>();
            foreach (var id in Enumerable.Range(1, totalPairs))
            {
                ids.Add(id);
                ids.Add(id);
            }
            ids = ids.OrderBy(_ => rng.Next()).ToList();

            // Asignar a PictureBox
            for (int i = 0; i < cards.Count; i++)
            {
                var pb = cards[i];
                pb.Click -= Card_Click;
                pb.Click += Card_Click;
                pb.SizeMode = PictureBoxSizeMode.Zoom;
                pb.Image = backIcon;
                int assignedId = ids[i];
                pb.Tag = new object[] { assignedId, frontIcons[assignedId - 1] };
                pb.Enabled = true;
            }
        }

        private void Card_Click(object sender, EventArgs e)
        {
            if (flipBackTimer.Enabled)
                return;

            var clicked = sender as PictureBox;
            if (clicked == null)
                return;

            if (firstClicked != null && clicked == firstClicked)
                return;

            var tag = clicked.Tag as object[];
            if (tag == null)
                return;

            // Mostrar icono frontal
            clicked.Image = (Image)tag[1];

            if (firstClicked == null)
            {
                firstClicked = clicked;
                return;
            }

            secondClicked = clicked;
            attempts++;
            UpdateScoreLabel();

            var firstId = (int)((object[])firstClicked.Tag)[0];
            var secondId = (int)((object[])secondClicked.Tag)[0];

            if (firstId == secondId)
            {
                // Pareja correcta
                firstClicked.Enabled = false;
                secondClicked.Enabled = false;
                firstClicked = null;
                secondClicked = null;
                matchesFound++;
                UpdateScoreLabel();

                if (matchesFound == totalPairs)
                {
                    var res = MessageBox.Show($"¡Has encontrado todas las parejas en {attempts} intentos!\n¿Reiniciar?", "Juego terminado", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                    if (res == DialogResult.Yes) SetupGame();
                }
            }
            else
            {
                // Esperar y voltear de nuevo
                flipBackTimer.Stop();
                flipBackTimer.Start();
            }
        }

        private void FlipBackTimer_Tick(object sender, EventArgs e)
        {
            flipBackTimer.Stop();
            if (firstClicked != null) firstClicked.Image = backIcon;
            if (secondClicked != null) secondClicked.Image = backIcon;
            firstClicked = null;
            secondClicked = null;
        }

        private void BtnRestart_Click(object sender, EventArgs e)
        {
            SetupGame();
        }

        private void UpdateScoreLabel()
        {
            if (lblScore != null)
                lblScore.Text = $"Parejas: {matchesFound}/{totalPairs}   Intentos: {attempts}";
        }

        // --- UTILIDADES ----------------------------------------------------

        private List<T> GetAllControls<T>(Control parent) where T : Control
        {
            var list = new List<T>();
            foreach (Control c in parent.Controls)
            {
                if (c is T t) list.Add(t);
                if (c.HasChildren) list.AddRange(GetAllControls<T>(c));
            }
            return list;
        }

        // Crea una imagen "icono" frontal: fondo circular y un símbolo (actúa como icono)
        private Image CreateIconImage(int width, int height, int id)
        {
            var symbols = new[] { "★", "♥", "♣", "♦", "☀", "☂", "☻", "♬", "✈", "✿", "⚽", "⚡", "♫", "✪", "☯", "☮", "✦", "✶" };
            string sym = symbols[(id - 1) % symbols.Length];

            var bmp = new Bitmap(width, height);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                // fondo circular
                var bg = ColorFromIndex(id);
                using (var brush = new SolidBrush(bg))
                {
                    g.FillEllipse(brush, 4, 4, width - 8, height - 8);
                }
                // símbolo centrado
                var f = new Font("Segoe UI Symbol", Math.Max(20, width / 3), FontStyle.Bold, GraphicsUnit.Pixel);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                g.DrawString(sym, f, Brushes.White, new RectangleF(0, 0, width, height), sf);
            }
            return bmp;
        }

        // Imagen de reverso tipo "icono"
        private Image CreateBackIcon(int width, int height)
        {
            var bmp = new Bitmap(width, height);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var pen = new Pen(Color.FromArgb(200, Color.DimGray), 6))
                {
                    g.DrawRectangle(pen, 6, 6, width - 12, height - 12);
                }
                var f = new Font("Segoe UI", Math.Max(18, width / 4), FontStyle.Bold, GraphicsUnit.Pixel);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                g.DrawString("?", f, Brushes.DimGray, new RectangleF(0, 0, width, height), sf);
            }
            return bmp;
        }

        // Color determinístico por índice
        private Color ColorFromIndex(int index)
        {
            int hue = (index * 37) % 360;
            return FromHsl(hue, 0.6, 0.55);
        }

        // Conversión HSL -> Color
        private Color FromHsl(double h, double s, double l)
        {
            h = h / 360.0;
            double r = l, g = l, b = l;
            if (s != 0)
            {
                double q = l < 0.5 ? l * (1 + s) : l + s - l * s;
                double p = 2 * l - q;
                r = HueToRgb(p, q, h + 1.0 / 3.0);
                g = HueToRgb(p, q, h);
                b = HueToRgb(p, q, h - 1.0 / 3.0);
            }
            return Color.FromArgb(255, (int)(r * 255), (int)(g * 255), (int)(b * 255));
        }

        private double HueToRgb(double p, double q, double t)
        {
            if (t < 0) t += 1;
            if (t > 1) t -= 1;
            if (t < 1.0 / 6.0) return p + (q - p) * 6 * t;
            if (t < 1.0 / 2.0) return q;
            if (t < 2.0 / 3.0) return p + (q - p) * (2.0 / 3.0 - t) * 6;
            return p;
        }
    }
}
