using System;
using System.Collections.Generic;
using System.Globalization;

namespace Calculator
{
    /// <summary>
    /// Kalkulyatorun hesablama hissəsi. Pəncərədən asılı deyil: düymələr yalnız buradakı metodları çağırır.
    /// </summary>
    public class CalculatorEngine
    {
        private const int MaxDigits = 16;

        private readonly char _separator;
        private decimal _value;          // ekrandakı ədədin tam dəqiqliklə qiyməti
        private decimal _left;           // əməliyyatın sol tərəfi
        private char _operator;          // gözləyən əməliyyat (yoxdursa '\0')
        private char _lastOperator;      // "=" təkrar basılanda istifadə olunur
        private decimal _lastRight;
        private bool _startNewNumber = true;
        private bool _hasOperand;        // əməliyyatdan sonra sağ tərəf daxil edilibmi

        public CalculatorEngine(char decimalSeparator)
        {
            _separator = decimalSeparator;
        }

        public string Display { get; private set; } = "0";
        public string Expression { get; private set; } = "";
        public bool HasError { get; private set; }
        public decimal Memory { get; private set; }
        public bool HasMemory { get; private set; }
        public List<string> History { get; } = new List<string>();

        public void Digit(char digit)
        {
            if (digit < '0' || digit > '9')
                throw new ArgumentOutOfRangeException(nameof(digit));

            BeginNumberIfNeeded();

            if (Display == "0")
                Display = digit.ToString();
            else if (Display == "-0")
                Display = "-" + digit;
            else if (CountDigits(Display) < MaxDigits)
                Display += digit;

            _value = Parse(Display);
        }

        public void DecimalPoint()
        {
            BeginNumberIfNeeded();

            if (Display.IndexOf(_separator) < 0)
                Display += _separator;
        }

        public void Operator(char operation)
        {
            if (HasError)
                return;

            // 2 + 3 * yazılanda əvvəlcə 2 + 3 hesablanır
            if (_operator != '\0' && _hasOperand)
            {
                if (!TryCompute(_left, _operator, _value, out decimal result))
                    return;
                SetValue(result);
            }

            _left = _value;
            _operator = operation;
            _lastOperator = '\0';
            _hasOperand = false;
            _startNewNumber = true;
            Expression = $"{Format(_left)} {operation}";
        }

        public void EqualsPressed()
        {
            if (HasError)
                return;

            decimal left, right;
            char operation;

            if (_operator != '\0')
            {
                left = _left;
                right = _value;
                operation = _operator;
            }
            else if (_lastOperator != '\0')
            {
                left = _value;
                right = _lastRight;
                operation = _lastOperator;
            }
            else
            {
                _startNewNumber = true;
                return;
            }

            string expression = $"{Format(left)} {operation} {Format(right)} =";
            if (!TryCompute(left, operation, right, out decimal result))
                return;

            _lastOperator = operation;
            _lastRight = right;
            _operator = '\0';
            _hasOperand = false;
            _startNewNumber = true;
            SetValue(result);
            Expression = expression;
            History.Insert(0, $"{expression} {Display}");
        }

        public void Percent()
        {
            // 200 + 10 % => 200 + 20, qalan hallarda ədəd 100-ə bölünür
            bool ofLeft = _operator == '+' || _operator == '-';
            Unary(v => ofLeft ? _left * v / 100 : v / 100);
        }

        public void Negate()
        {
            if (HasError)
                return;

            if (_startNewNumber)
            {
                Unary(v => -v);
                return;
            }

            Display = Display.StartsWith("-") ? Display.Substring(1) : "-" + Display;
            _value = Parse(Display);
        }

        public void Square() => Unary(v => v * v);

        public void Reciprocal()
        {
            if (!HasError && _value == 0)
                Fail("Cannot divide by zero");
            else
                Unary(v => 1 / v);
        }

        public void SquareRoot()
        {
            if (!HasError && _value < 0)
                Fail("Invalid input");
            else
                Unary(Sqrt);
        }

        public void Backspace()
        {
            if (HasError)
            {
                Clear();
                return;
            }
            if (_startNewNumber)
                return;

            Display = Display.Substring(0, Display.Length - 1);
            if (Display == "" || Display == "-")
                Display = "0";
            _value = Parse(Display);
        }

        public void ClearEntry()
        {
            if (HasError)
            {
                Clear();
                return;
            }
            Display = "0";
            _value = 0;
            _startNewNumber = false;
            _hasOperand = _operator != '\0';
        }

        public void Clear()
        {
            Display = "0";
            Expression = "";
            HasError = false;
            _value = _left = _lastRight = 0;
            _operator = _lastOperator = '\0';
            _startNewNumber = true;
            _hasOperand = false;
        }

        public void MemoryClear()
        {
            Memory = 0;
            HasMemory = false;
        }

        public void MemoryRecall()
        {
            if (!HasMemory)
                return;
            if (HasError)
                Clear();
            SetValue(Memory);
            _startNewNumber = true;
            _hasOperand = true;
        }

        public void MemoryStore() => ChangeMemory(_ => _value);
        public void MemoryAdd() => ChangeMemory(m => m + _value);
        public void MemorySubtract() => ChangeMemory(m => m - _value);

        /// <summary>Yaddaşdakı ədədin ekranda göründüyü forması.</summary>
        public string MemoryText => Format(Memory);

        private void ChangeMemory(Func<decimal, decimal> change)
        {
            if (HasError)
                return;
            try
            {
                Memory = change(Memory);
                HasMemory = true;
                _startNewNumber = true;
            }
            catch (OverflowException)
            {
                Fail("Overflow");
            }
        }

        private void BeginNumberIfNeeded()
        {
            if (HasError)
                Clear();
            if (_startNewNumber)
            {
                if (_operator == '\0')
                    Expression = "";
                Display = "0";
                _value = 0;
                _startNewNumber = false;
            }
            _hasOperand = true;
        }

        private void Unary(Func<decimal, decimal> function)
        {
            if (HasError)
                return;
            try
            {
                SetValue(function(_value));
                _startNewNumber = true;
                _hasOperand = true;
            }
            catch (OverflowException)
            {
                Fail("Overflow");
            }
        }

        private bool TryCompute(decimal left, char operation, decimal right, out decimal result)
        {
            result = 0;
            if (operation == '/' && right == 0)
            {
                Fail("Cannot divide by zero");
                return false;
            }
            try
            {
                switch (operation)
                {
                    case '+': result = left + right; break;
                    case '-': result = left - right; break;
                    case '*': result = left * right; break;
                    case '/': result = left / right; break;
                    default: throw new ArgumentOutOfRangeException(nameof(operation));
                }
                return true;
            }
            catch (OverflowException)
            {
                Fail("Overflow");
                return false;
            }
        }

        private void SetValue(decimal value)
        {
            _value = value;
            Display = Format(value);
        }

        private void Fail(string message)
        {
            Clear();
            HasError = true;
            Display = message;
        }

        private static decimal Sqrt(decimal value)
        {
            if (value == 0)
                return 0;
            decimal root = (decimal)Math.Sqrt((double)value);
            // double nəticəsini decimal dəqiqliyinə çatdırır
            for (int i = 0; i < 3 && root != 0; i++)
                root = (root + value / root) / 2;
            return root;
        }

        private static int CountDigits(string text)
        {
            int count = 0;
            foreach (char c in text)
                if (char.IsDigit(c))
                    count++;
            return count;
        }

        private decimal Parse(string text)
            => decimal.Parse(text.Replace(_separator, '.'), NumberStyles.Float, CultureInfo.InvariantCulture);

        private string Format(decimal value)
        {
            if (value == 0)
                return "0";

            decimal abs = Math.Abs(value);
            string text;
            if (abs >= 10000000000000000m || abs < 0.000000000001m)
            {
                text = ((double)value).ToString("0.##########E+0", CultureInfo.InvariantCulture);
            }
            else
            {
                int integerDigits = abs < 1 ? 0 : decimal.Truncate(abs).ToString(CultureInfo.InvariantCulture).Length;
                decimal rounded = Math.Round(value, MaxDigits - integerDigits);
                text = rounded.ToString("0.################", CultureInfo.InvariantCulture);
            }
            return text.Replace('.', _separator);
        }
    }
}
