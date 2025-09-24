using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace DichotomyFinder
{
    public partial class MinFinderForm : Form
    {
        private TextBox txtA, txtB, txtEps, txtExpression;
        private Label lblA, lblB, lblEps, lblExpression, lblOutcome, lblTip;
        private PictureBox picGraph;
        private MenuStrip menuBar;
        private ToolStripMenuItem miCompute, miReset, miExit, miInfo;
        private ErrorProvider ep;

        public MinFinderForm()
        {
            BuildUI();
        }

        private void BuildUI()
        {
            this.Text = "Метод дихотомии для минимума f(x)";
            this.Width = 900;
            this.Height = 600;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;

            ep = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };

            menuBar = new MenuStrip();
            miCompute = new ToolStripMenuItem("Вычислить");
            miReset   = new ToolStripMenuItem("Очистить");
            miExit    = new ToolStripMenuItem("Закрыть");
            miInfo    = new ToolStripMenuItem("Справка");
            menuBar.Items.AddRange(new ToolStripItem[] { miCompute, miReset, miExit, miInfo });
            this.MainMenuStrip = menuBar;
            this.Controls.Add(menuBar);

            miCompute.Click += (s, e) => ExecuteCalculation();
            miReset.Click   += (s, e) => ResetAll();
            miExit.Click    += (s, e) => this.Close();
            miInfo.Click    += (s, e) => ShowInstructions();

            lblExpression = new Label { Text = "f(x) =", Left = 15, Top = 40, Width = 50 };
            txtExpression = new TextBox { Left = 70, Top = 36, Width = 890, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, PlaceholderText = "пример: sin(x)+0.1*x^2" };

            lblA = new Label { Text = "a =", Left = 15, Top = 75, Width = 30 };
            txtA = new TextBox { Left = 45, Top = 72, Width = 120, PlaceholderText = "левая граница" };

            lblB = new Label { Text = "b =", Left = 185, Top = 75, Width = 30 };
            txtB = new TextBox { Left = 215, Top = 72, Width = 120, PlaceholderText = "правая граница" };

            lblEps = new Label { Text = "ε =", Left = 355, Top = 75, Width = 30 };
            txtEps = new TextBox { Left = 385, Top = 72, Width = 120, PlaceholderText = "точность, например 1e-4" };

            lblOutcome = new Label { Text = "Результат: —", Left = 15, Top = 110, Width = 950, AutoEllipsis = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            lblTip = new Label { Text = "Функция должна быть унимодальной на [a, b].", Left = 15, Top = 130, Width = 950, ForeColor = Color.DimGray };

            picGraph = new PictureBox { Left = 10, Top = 150, Width = 880, Height = 400, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom, BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };

            this.Controls.AddRange(new Control[] { lblExpression, txtExpression, lblA, txtA, lblB, txtB, lblEps, txtEps, lblOutcome, lblTip, picGraph });
        }

        private void ShowInstructions()
        {
            MessageBox.Show(
                "Найти минимум функции f(x) методом дихотомии на [a,b] с точностью ε.\n\n" +
                "Поддерживаются: + - * / ^, скобки (), переменная x, функции sin cos tan asin acos atan exp ln log sqrt abs sign\n" +
                "Константы: pi, e\n\nПримеры: sin(x)+0.1*x^2, exp(-x^2)+0.5*x, abs(x-2)+(x-2)^2, ln(x+5)",
                "Справка", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ResetAll()
        {
            ep.Clear();
            txtExpression.Text = "";
            txtA.Text = "";
            txtB.Text = "";
            txtEps.Text = "";
            lblOutcome.Text = "Результат: —";
            picGraph.Image = null;
        }

        private void ExecuteCalculation()
        {
            try
            {
                ep.Clear();
                string exprText = (txtExpression.Text ?? "").Trim().Replace(',', '.');
                if (string.IsNullOrWhiteSpace(exprText)) { ep.SetError(txtExpression, "Введите f(x)"); throw new Exception("Введите f(x)"); }

                if (!ParseDouble(txtA.Text, out double a)) { ep.SetError(txtA, "Некорректное число"); throw new Exception("a должно быть числом"); }
                if (!ParseDouble(txtB.Text, out double b)) { ep.SetError(txtB, "Некорректное число"); throw new Exception("b должно быть числом"); }
                if (!ParseDouble(txtEps.Text, out double eps) || eps <= 0) { ep.SetError(txtEps, "ε > 0"); throw new Exception("ε должно быть > 0"); }
                if (a >= b) { ep.SetError(txtA, "a < b"); ep.SetError(txtB, "b > a"); throw new Exception("Должно быть a < b"); }
                if (eps >= (b - a)) { ep.SetError(txtEps, "ε < b-a"); throw new Exception("ε должно быть меньше интервала"); }

                var expr = new Expression(exprText);

                int probeN = 800;
                int bad = 0; double ymin = double.PositiveInfinity, ymax = double.NegativeInfinity;
                for (int i = 0; i <= probeN; i++)
                {
                    double x = a + (b - a) * i / (double)probeN;
                    double y = expr.Evaluate(x);
                    if (double.IsNaN(y) || double.IsInfinity(y)) { bad++; continue; }
                    ymin = Math.Min(ymin, y); ymax = Math.Max(ymax, y);
                }
                if (bad > 0) throw new Exception("Есть точки NaN/∞ на интервале");

                int maxIter = 10000;
                double delta = Math.Min(eps / 4, (b - a) * 1e-6);
                double left = a, right = b;
                int iter = 0;
                long calls = 0;

                while ((right - left) > eps && iter < maxIter)
                {
                    double mid = (left + right) / 2;
                    double x1 = mid - delta, x2 = mid + delta;
                    double f1 = expr.Evaluate(x1); calls++;
                    double f2 = expr.Evaluate(x2); calls++;

                    if (double.IsNaN(f1) || double.IsNaN(f2) || double.IsInfinity(f1) || double.IsInfinity(f2))
                        throw new Exception("f(x) недопустимо");

                    if (f1 <= f2) right = x2; else left = x1;
                    iter++;
                }

                if (iter >= maxIter) throw new Exception("Превышен лимит итераций");

                double xmin = (left + right) / 2, fmin = expr.Evaluate(xmin); calls++;
                DrawGraph(expr, a, b, xmin, fmin, ymin, ymax);

                lblOutcome.Text = $"Результат: x* ≈ {xmin:G8}, f(x*) ≈ {fmin:G8}, итераций: {iter}, вызовов f: {calls}";
            }
            catch (ParseException pe) { MessageBox.Show("Ошибка формулы: " + pe.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void DrawGraph(Expression expr, double a, double b, double xmin, double fmin, double yminScan, double ymaxScan)
        {
            int W = picGraph.Width, H = picGraph.Height;
            Bitmap bmp = new Bitmap(W, H);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                int L = 50, R = 20, T = 20, B = 40;
                Rectangle rect = new Rectangle(L, T, W - L - R, H - T - B);
                if (rect.Width <= 0 || rect.Height <= 0) { picGraph.Image = bmp; return; }

                Pen grid = new Pen(Color.Gainsboro, 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot };
                Pen axis = new Pen(Color.Gray, 1);
                SolidBrush txtBrush = new SolidBrush(Color.DimGray);
                Font fnt = this.Font;

                int n = 600; double step = (b - a) / (n - 1);
                double ymin = double.PositiveInfinity, ymax = double.NegativeInfinity;
                double[] xs = new double[n], ys = new double[n];
                for (int i = 0; i < n; i++)
                {
                    double x = a + i * step;
                    double y = expr.Evaluate(x);
                    xs[i] = x; ys[i] = y;
                    if (!double.IsNaN(y) && !double.IsInfinity(y)) { ymin = Math.Min(ymin, y); ymax = Math.Max(ymax, y); }
                }
                if (double.IsNaN(ymin) || double.IsInfinity(ymin) || double.IsNaN(ymax) || double.IsInfinity(ymax) || ymin == ymax) { ymin = yminScan; ymax = ymaxScan; if (ymin == ymax) { ymin -= 1; ymax += 1; } }
                double pad = 0.08 * (ymax - ymin); ymin -= pad; ymax += pad;

                Func<double, int> X = x => rect.Left + (int)Math.Round((x - a) / (b - a) * rect.Width);
                Func<double, int> Y = y => rect.Top + rect.Height - (int)Math.Round((y - ymin) / (ymax - ymin) * rect.Height);

                for (int i = 0; i <= 5; i++)
                {
                    double xv = a + (b - a) * i / 5.0;
                    int px = X(xv); g.DrawLine(grid, px, rect.Top, px, rect.Bottom);
                    string sx = xv.ToString("G5", CultureInfo.InvariantCulture);
                    SizeF sz = g.MeasureString(sx, fnt);
                    g.DrawString(sx, fnt, txtBrush, px - sz.Width / 2f, rect.Bottom + 4);
                }
                for (int i = 0; i <= 5; i++)
                {
                    double yv = ymin + (ymax - ymin) * i / 5.0;
                    int py = Y(yv); g.DrawLine(grid, rect.Left, py, rect.Right, py);
                    string sy = yv.ToString("G5", CultureInfo.InvariantCulture);
                    SizeF sz = g.MeasureString(sy, fnt);
                    g.DrawString(sy, fnt, txtBrush, 4, py - sz.Height / 2f);
                }

                g.DrawRectangle(axis, rect);

                using (Pen linePen = new Pen(Color.RoyalBlue, 2))
                {
                    Point? prev = null;
                    for (int i = 0; i < n; i++)
                    {
                        if (double.IsNaN(ys[i]) || double.IsInfinity(ys[i])) { prev = null; continue; }
                        Point pt = new Point(X(xs[i]), Y(ys[i]));
                        if (prev.HasValue) g.DrawLine(linePen, prev.Value, pt);
                        prev = pt;
                    }
                }

                using (SolidBrush minBrush = new SolidBrush(Color.Red))
                {
                    Point minPt = new Point(X(xmin), Y(fmin));
                    g.FillEllipse(minBrush, minPt.X - 4, minPt.Y - 4, 8, 8);
                }

                g.DrawString("x", fnt, txtBrush, rect.Right + 5, rect.Bottom - 15);
                g.DrawString("f(x)", fnt, txtBrush, 5, rect.Top - 5);
            }

            picGraph.Image = bmp;
        }

        private bool ParseDouble(string s, out double val)
        {
            s = (s ?? "").Trim().Replace(',', '.');
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out val);
        }
    }

    public class Expression
    {
        private readonly List<Token> rpn;

        public Expression(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) throw new ParseException("Пустая строка");
            rpn = ToRpn(Tokenize(Normalize(input)));
            if (rpn.Count == 0) throw new ParseException("Не удалось разобрать выражение");
        }

        public double Evaluate(double x)
        {
            Stack<double> stack = new Stack<double>();
            foreach (Token t in rpn)
            {
                switch (t.Type)
                {
                    case T.Number: stack.Push(t.Value); break;
                    case T.Variable: stack.Push(x); break;
                    case T.Unary: stack.Push(t.UnaryOp == UOp.Minus ? -stack.Pop() : stack.Pop()); break;
                    case T.Binary:
                        double b = stack.Pop(), a = stack.Pop();
                        switch (t.BinaryOp) { case BOp.Add: stack.Push(a + b); break; case BOp.Sub: stack.Push(a - b); break; case BOp.Mul: stack.Push(a * b); break; case BOp.Div: stack.Push(a / b); break; case BOp.Pow: stack.Push(Math.Pow(a, b)); break; default: throw new ParseException("Неизвестная бинарная операция"); }
                        break;
                    case T.Function:
                        double val = stack.Pop();
                        switch (t.FuncName)
                        {
                            case "sin": stack.Push(Math.Sin(val)); break;
                            case "cos": stack.Push(Math.Cos(val)); break;
                            case "tan": stack.Push(Math.Tan(val)); break;
                            case "asin": stack.Push(Math.Asin(val)); break;
                            case "acos": stack.Push(Math.Acos(val)); break;
                            case "atan": stack.Push(Math.Atan(val)); break;
                            case "exp": stack.Push(Math.Exp(val)); break;
                            case "ln": stack.Push(Math.Log(val)); break;
                            case "log": stack.Push(Math.Log10(val)); break;
                            case "sqrt": stack.Push(Math.Sqrt(val)); break;
                            case "abs": stack.Push(Math.Abs(val)); break;
                            case "sign": stack.Push(Math.Sign(val)); break;
                            default: throw new ParseException("Неизвестная функция " + t.FuncName);
                        }
                        break;
                    default: throw new ParseException("Некорректный токен при вычислении");
                }
            }
            if (stack.Count != 1) throw new ParseException("Ошибка вычисления выражения");
            return stack.Pop();
        }

        private enum T { Number, Variable, Function, LParen, RParen, Comma, Binary, Unary }
        private enum BOp { Add, Sub, Mul, Div, Pow }
        private enum UOp { Plus, Minus }

        private class Token
        {
            public T Type;
            public double Value;
            public string FuncName;
            public BOp BinaryOp;
            public UOp UnaryOp;
            public int Precedence;
            public bool RightAssoc;
        }

        private static string Normalize(string s)
        {
            s = s.Trim().ToLowerInvariant().Replace(" ", "").Replace("\t", "").Replace(',', '.');
            s = s.Replace("pi", Math.PI.ToString(CultureInfo.InvariantCulture)).Replace("ℯ", "e");
            return s;
        }

        private static List<Token> Tokenize(string s)
        {
            List<Token> tokens = new List<Token>();
            int i = 0; bool expectUnary = true;

            while (i < s.Length)
            {
                char c = s[i];

                if (char.IsDigit(c) || (c == '.' && i + 1 < s.Length && char.IsDigit(s[i + 1])))
                {
                    int start = i;
                    i++;
                    while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
                    if (i < s.Length && (s[i] == 'e' || s[i] == 'E'))
                    {
                        int j = i + 1; if (j < s.Length && (s[j] == '+' || s[j] == '-')) j++; while (j < s.Length && char.IsDigit(s[j])) j++; i = j;
                    }
                    string num = s.Substring(start, i - start);
                    if (!double.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out double val)) throw new ParseException("Не удалось распознать число \"" + num + "\"");
                    tokens.Add(new Token { Type = T.Number, Value = val }); expectUnary = false; continue;
                }

                if (c == 'x') { tokens.Add(new Token { Type = T.Variable }); i++; expectUnary = false; continue; }
                if (c == 'e') { tokens.Add(new Token { Type = T.Number, Value = Math.E }); i++; expectUnary = false; continue; }

                if (char.IsLetter(c))
                {
                    int start = i; i++; while (i < s.Length && char.IsLetter(s[i])) i++;
                    string name = s.Substring(start, i - start);
                    string[] funcs = { "sin","cos","tan","asin","acos","atan","exp","ln","log","sqrt","abs","sign" };
                    if (Array.IndexOf(funcs, name) == -1) throw new ParseException("Неизвестная функция \"" + name + "\"");
                    tokens.Add(new Token { Type = T.Function, FuncName = name }); expectUnary = true; continue;
                }

                if (c == '(') { tokens.Add(new Token { Type = T.LParen }); i++; expectUnary = true; continue; }
                if (c == ')') { tokens.Add(new Token { Type = T.RParen }); i++; expectUnary = false; continue; }
                if (c == ',') { tokens.Add(new Token { Type = T.Comma }); i++; expectUnary = true; continue; }

                if (c == '+') { tokens.Add(expectUnary ? new Token { Type = T.Unary, UnaryOp = UOp.Plus } : Bin(BOp.Add, 1, false)); i++; expectUnary = true; continue; }
                if (c == '-') { tokens.Add(expectUnary ? new Token { Type = T.Unary, UnaryOp = UOp.Minus } : Bin(BOp.Sub, 1, false)); i++; expectUnary = true; continue; }
                if (c == '*') { tokens.Add(Bin(BOp.Mul, 2, false)); i++; expectUnary = true; continue; }
                if (c == '/') { tokens.Add(Bin(BOp.Div, 2, false)); i++; expectUnary = true; continue; }
                if (c == '^') { tokens.Add(Bin(BOp.Pow, 3, true)); i++; expectUnary = true; continue; }

                throw new ParseException($"Неожиданный символ '{c}' на позиции {i + 1}");
            }

            return tokens;
        }

        private static Token Bin(BOp op, int prec, bool right) => new Token { Type = T.Binary, BinaryOp = op, Precedence = prec, RightAssoc = right };

        private static List<Token> ToRpn(List<Token> tokens)
        {
            List<Token> outp = new List<Token>(); Stack<Token> st = new Stack<Token>();
            foreach (var t in tokens)
            {
                if (t.Type == T.Number || t.Type == T.Variable) outp.Add(t);
                else if (t.Type == T.Function) st.Push(t);
                else if (t.Type == T.Unary) { t.Precedence = 4; t.RightAssoc = true; while (st.Count > 0 && IsOp(st.Peek()) && (st.Peek().Precedence > t.Precedence || (st.Peek().Precedence == t.Precedence && !t.RightAssoc))) outp.Add(st.Pop()); st.Push(t); }
                else if (t.Type == T.Binary) { while (st.Count > 0 && IsOp(st.Peek()) && (st.Peek().Precedence > t.Precedence || (st.Peek().Precedence == t.Precedence && !t.RightAssoc))) outp.Add(st.Pop()); st.Push(t); }
                else if (t.Type == T.LParen) st.Push(t);
                else if (t.Type == T.Comma) { while (st.Count > 0 && st.Peek().Type != T.LParen) outp.Add(st.Pop()); if (st.Count == 0) throw new ParseException("Лишняя запятая или пропущена скобка"); }
                else if (t.Type == T.RParen) { while (st.Count > 0 && st.Peek().Type != T.LParen) outp.Add(st.Pop()); if (st.Count == 0) throw new ParseException("Несогласованные скобки"); st.Pop(); if (st.Count > 0 && st.Peek().Type == T.Function) outp.Add(st.Pop()); }
            }
            while (st.Count > 0) { var t = st.Pop(); if (t.Type == T.LParen || t.Type == T.RParen) throw new ParseException("Несогласованные скобки"); outp.Add(t); }
            return outp;
        }

        private static bool IsOp(Token t) => t.Type == T.Binary || t.Type == T.Unary;
    }

    public class ParseException : Exception { public ParseException(string msg) : base(msg) { } }
}
