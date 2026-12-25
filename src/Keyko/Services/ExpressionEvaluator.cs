using System;
using System.Collections.Generic;
using System.Globalization;

namespace Keyko.Services;

/// <summary>
/// Tiny recursive-descent arithmetic evaluator for the launcher overlay:
/// + - * / % ^, parentheses, unary signs, constants pi/e and single-argument
/// functions (sqrt, cbrt, abs, round, floor, ceil, sin, cos, tan, ln, log, log10).
/// No code execution, no reflection — safe on arbitrary typed text.
/// </summary>
public static class ExpressionEvaluator
{
    public static bool TryEvaluate(string? expression, out double result, out string formatted)
    {
        result = 0;
        formatted = "";
        if (string.IsNullOrWhiteSpace(expression)) return false;

        var src = expression.Trim();
        if (src.Length > 200) return false;

        // must look like math, not a plain search term: needs a digit and an operator/function/paren
        bool hasDigit = false, hasOperator = false, hasLetter = false;
        foreach (var c in src)
        {
            if (char.IsDigit(c)) hasDigit = true;
            else if (c is '+' or '-' or '*' or '/' or '%' or '^' or '(' or ')') hasOperator = true;
            else if (char.IsLetter(c)) hasLetter = true;
            else if (c is not ('.' or ',' or ' ' or 'π')) return false;
        }
        if (!hasDigit) return false;
        if (!hasOperator && !hasLetter) return false; // plain number: don't hijack searches like "7 zip"

        try
        {
            var p = new Parser(src.Replace(',', '.'));
            var v = p.ParseExpression();
            p.SkipSpace();
            if (!p.AtEnd || double.IsNaN(v) || double.IsInfinity(v)) return false;
            result = v;
            formatted = Format(v);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static string Format(double v)
    {
        if (Math.Abs(v - Math.Round(v)) < 1e-10 && Math.Abs(v) < 1e15)
            return ((long)Math.Round(v)).ToString(CultureInfo.InvariantCulture);
        return Math.Round(v, 10).ToString("0.##########", CultureInfo.InvariantCulture);
    }

    private sealed class Parser
    {
        private readonly string _s;
        private int _i;

        public Parser(string s) => _s = s;

        public bool AtEnd => _i >= _s.Length;

        public void SkipSpace()
        {
            while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++;
        }

        private char Peek() { SkipSpace(); return _i < _s.Length ? _s[_i] : '\0'; }

        private bool Take(char c)
        {
            if (Peek() == c) { _i++; return true; }
            return false;
        }

        // expression := term (('+'|'-') term)*
        public double ParseExpression()
        {
            var v = ParseTerm();
            while (true)
            {
                var c = Peek();
                if (c == '+') { _i++; v += ParseTerm(); }
                else if (c == '-') { _i++; v -= ParseTerm(); }
                else return v;
            }
        }

        // term := power (('*'|'/'|'%') power)*
        private double ParseTerm()
        {
            var v = ParsePower();
            while (true)
            {
                var c = Peek();
                if (c == '*') { _i++; v *= ParsePower(); }
                else if (c == '/') { _i++; var d = ParsePower(); if (d == 0) throw new DivideByZeroException(); v /= d; }
                else if (c == '%') { _i++; var d = ParsePower(); if (d == 0) throw new DivideByZeroException(); v %= d; }
                else return v;
            }
        }

        // power := unary ('^' power)?   (right-associative)
        private double ParsePower()
        {
            var v = ParseUnary();
            if (Take('^')) v = Math.Pow(v, ParsePower());
            return v;
        }

        // unary := ('+'|'-') unary | primary
        private double ParseUnary()
        {
            var c = Peek();
            if (c == '+') { _i++; return ParseUnary(); }
            if (c == '-') { _i++; return -ParseUnary(); }
            return ParsePrimary();
        }

        private double ParsePrimary()
        {
            var c = Peek();
            if (c == '(')
            {
                _i++;
                var v = ParseExpression();
                if (!Take(')')) throw new FormatException("missing )");
                return v;
            }
            if (c == 'π') { _i++; return Math.PI; }
            if (char.IsDigit(c) || c == '.') return ParseNumber();
            if (char.IsLetter(c)) return ParseIdentifier();
            throw new FormatException("unexpected token");
        }

        private double ParseNumber()
        {
            SkipSpace();
            var start = _i;
            bool dot = false;
            while (_i < _s.Length && (char.IsDigit(_s[_i]) || (_s[_i] == '.' && !dot)))
            {
                if (_s[_i] == '.') dot = true;
                _i++;
            }
            // scientific notation: 1e3, 2.5e-4
            if (_i < _s.Length && (_s[_i] == 'e' || _s[_i] == 'E'))
            {
                int save = _i;
                _i++;
                if (_i < _s.Length && (_s[_i] == '+' || _s[_i] == '-')) _i++;
                if (_i < _s.Length && char.IsDigit(_s[_i]))
                    while (_i < _s.Length && char.IsDigit(_s[_i])) _i++;
                else _i = save;
            }
            return double.Parse(_s[start.._i], CultureInfo.InvariantCulture);
        }

        private double ParseIdentifier()
        {
            SkipSpace();
            var start = _i;
            while (_i < _s.Length && char.IsLetter(_s[_i])) _i++;
            var name = _s[start.._i].ToLowerInvariant();
            switch (name)
            {
                case "pi": return Math.PI;
                case "e": return Math.E;
                case "tau": return Math.PI * 2;
            }

            if (!Take('(')) throw new FormatException("expected (");
            var arg = ParseExpression();
            if (!Take(')')) throw new FormatException("missing )");

            return name switch
            {
                "sqrt" => Math.Sqrt(arg),
                "cbrt" => Math.Cbrt(arg),
                "abs" => Math.Abs(arg),
                "round" => Math.Round(arg),
                "floor" => Math.Floor(arg),
                "ceil" => Math.Ceiling(arg),
                "sin" => Math.Sin(arg),
                "cos" => Math.Cos(arg),
                "tan" => Math.Tan(arg),
                "ln" or "log" => Math.Log(arg),
                "log10" => Math.Log10(arg),
                _ => throw new FormatException("unknown function " + name),
            };
        }
    }
}
