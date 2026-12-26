using System;
using System.Drawing;
using System.Windows.Forms;

namespace Calculator
{
    public partial class Form1 : Form
    {
        private readonly CalculatorEngine _engine = new CalculatorEngine('.');

        public Form1()
        {
            InitializeComponent();

            // Ekran yalnız düymələr və klaviatura ilə dəyişir
            txtBx_Result.ReadOnly = true;
            txtBx_Result.BackColor = SystemColors.Window;
            txtBx_Result.TabStop = false;

            // Uzun ifadə pəncərədən kənara çıxmasın
            lbl_currentOperation.AutoSize = false;
            lbl_currentOperation.AutoEllipsis = true;
            lbl_currentOperation.Font = new Font("Segoe UI Black", 14F, FontStyle.Bold);
            lbl_currentOperation.Size = new Size(249, 32);

            KeyPreview = true;
            KeyPress += Form1_KeyPress;
            RefreshScreen();
        }

        private void RefreshScreen()
        {
            txtBx_Result.Text = _engine.Display;
            lbl_currentOperation.Text = _engine.Expression;

            // Ədəd və ya xəta mətni ekrana sığmırsa, şrift kiçilir
            float size = 21.75F;
            while (size > 9F)
            {
                using (var font = new Font(txtBx_Result.Font.FontFamily, size, FontStyle.Bold))
                    if (TextRenderer.MeasureText(txtBx_Result.Text, font).Width <= txtBx_Result.ClientSize.Width)
                        break;
                size -= 1F;
            }
            if (Math.Abs(txtBx_Result.Font.Size - size) > 0.1F)
                txtBx_Result.Font = new Font(txtBx_Result.Font.FontFamily, size, FontStyle.Bold);
        }

        private void Button_Click(object sender, EventArgs e)
        {
            if (sender is Button btn)
                PressKey(btn.Text[0]);
        }

        private void operator_click(object sender, EventArgs e)
        {
            if (sender is Button btn)
                PressKey(btn.Text[0]);
        }

        private void Form1_KeyPress(object sender, KeyPressEventArgs e)
        {
            PressKey(e.KeyChar);
            e.Handled = true;
        }

        private void PressKey(char key)
        {
            if (key >= '0' && key <= '9')
                _engine.Digit(key);
            else if (key == '.' || key == ',')
                _engine.DecimalPoint();
            else if (key == '+' || key == '-' || key == '*' || key == '/')
                _engine.Operator(key);
            else if (key == '=')
                _engine.EqualsPressed();
            else
                return;

            RefreshScreen();
        }

        // Enter seçilmiş düyməni yox, bərabərliyi basmalıdır
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Enter:
                    _engine.EqualsPressed();
                    break;
                case Keys.Back:
                    _engine.Backspace();
                    break;
                case Keys.Delete:
                    _engine.ClearEntry();
                    break;
                case Keys.Escape:
                    _engine.Clear();
                    break;
                default:
                    return base.ProcessCmdKey(ref msg, keyData);
            }
            RefreshScreen();
            return true;
        }

        private void button13_Click(object sender, EventArgs e)
        {
            _engine.ClearEntry();
            RefreshScreen();
        }

        private void btn_clear_Click(object sender, EventArgs e)
        {
            _engine.Clear();
            RefreshScreen();
        }

        private void btn_equal_Click(object sender, EventArgs e)
        {
            _engine.EqualsPressed();
            RefreshScreen();
        }

        private void btn_PlusMinus_MouseClick(object sender, MouseEventArgs e)
        {
            _engine.Negate();
            RefreshScreen();
        }

        private void btn_square_MouseClick(object sender, MouseEventArgs e)
        {
            _engine.Square();
            RefreshScreen();
        }
    }
}
