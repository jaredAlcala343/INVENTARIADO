using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Collections.Generic;

namespace InventorySystem.Services
{
    /// <summary>
    /// Genera e imprime codigos de barras Code-128 y EAN-13
    /// </summary>
    public class BarcodeService
    {
        // ─── GENERACION DE IMAGEN ─────────────────────────────────────
        public static Bitmap GenerateBarcodeImage(string code, int width = 300, int height = 100,
            string label = null, bool showText = true)
        {
            var bmp = new Bitmap(width, height);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                DrawCode128(g, code, new Rectangle(0, 0, width, showText ? height - 20 : height));
                if (showText && !string.IsNullOrEmpty(label ?? code))
                {
                    using (var font = new Font("Arial", 8))
                    {
                        string txt = label ?? code;
                        var size = g.MeasureString(txt, font);
                        g.DrawString(txt, font, Brushes.Black,
                            (width - size.Width) / 2, height - 18);
                    }
                }
            }
            return bmp;
        }

        private static void DrawCode128(Graphics g, string code, Rectangle area)
        {
            // Codificacion Code-128 simplificada (subset B: ASCII 32-127)
            int[] startB = { 104 };
            int[] stopCode = { 106 };
            int[] patterns = GetCode128Patterns();

            var bars = new List<int>();
            foreach (int b in startB) bars.Add(b);

            int checksum = 104; // Start B value
            int pos = 1;
            foreach (char c in code)
            {
                int val = c - 32;
                if (val < 0 || val > 94) val = 0;
                bars.Add(val);
                checksum += val * pos++;
            }
            bars.Add(checksum % 103);
            foreach (int s in stopCode) bars.Add(s);

            // Dibujar barras
            int totalBits = 0;
            foreach (int b in bars) totalBits += CountBits(patterns[b]);
            totalBits += 13; // quiet zones

            float unitWidth = (float)area.Width / totalBits;
            float x = area.X + unitWidth * 6; // quiet zone izquierda
            bool isBlack = true;

            foreach (int barIdx in bars)
            {
                string pattern = Convert.ToString(patterns[barIdx], 2).PadLeft(11, '0');
                foreach (char bit in pattern)
                {
                    float w = unitWidth;
                    if (bit == '1')
                        g.FillRectangle(isBlack ? Brushes.Black : Brushes.White,
                            x, area.Y, w, area.Height);
                    isBlack = !isBlack;
                    x += w;
                }
                isBlack = true;
            }
        }

        private static int CountBits(int pattern) => 11; // Code128 siempre 11 modulos

        private static int[] GetCode128Patterns()
        {
            // Patrones Code-128 (11 bits cada uno, valores simbolo 0-106)
            return new int[] {
                0b11011001100, 0b11001101100, 0b11001100110, 0b10010011000,
                0b10010001100, 0b10001001100, 0b10011001000, 0b10011000100,
                0b10001100100, 0b11001001000, 0b11001000100, 0b11000100100,
                0b10110011100, 0b10011011100, 0b10011001110, 0b10111001100,
                0b10011101100, 0b10011100110, 0b11001110010, 0b11001011100,
                0b11001001110, 0b11011100100, 0b11001110100, 0b11101101110,
                0b11101001100, 0b11100101100, 0b11100100110, 0b11101100100,
                0b11100110100, 0b11100110010, 0b11011011000, 0b11011000110,
                0b11000110110, 0b10100011000, 0b10001011000, 0b10001000110,
                0b10110001000, 0b10001101000, 0b10001100010, 0b11010001000,
                0b11000101000, 0b11000100010, 0b10110111000, 0b10110001110,
                0b10001101110, 0b10111011000, 0b10111000110, 0b10001110110,
                0b11101110110, 0b11010001110, 0b11000101110, 0b11011101000,
                0b11011100010, 0b11011101110, 0b11101011000, 0b11101000110,
                0b11100010110, 0b11101101000, 0b11101100010, 0b11100011010,
                0b11101111010, 0b11001000010, 0b11110001010, 0b10100110000,
                0b10100001100, 0b10010110000, 0b10010000110, 0b10000101100,
                0b10000100110, 0b10110010000, 0b10110000100, 0b10011010000,
                0b10011000010, 0b10000110100, 0b10000110010, 0b11000010010,
                0b11001010000, 0b11110111010, 0b11000010100, 0b10001111010,
                0b10100111100, 0b10010111100, 0b10010011110, 0b10111100100,
                0b10011110100, 0b10011110010, 0b11110100100, 0b11110010100,
                0b11110010010, 0b11011011110, 0b11011110110, 0b11110110110,
                0b10101111000, 0b10100011110, 0b10001011110, 0b10111101000,
                0b10111100010, 0b11110101000, 0b11110100010, 0b10111011110,
                0b10111101110, 0b11101011110, 0b11110101110,
                0b11010000100, 0b11010010000, 0b11010011100, // 104=StartB, 105=StartC, 106=Stop
                0b1100011101011  // Stop (13 bits)
            };
        }

        // ─── IMPRESION ────────────────────────────────────────────────
        public static void PrintBarcodes(List<BarcodeLabel> labels, string printerName = null)
        {
            var pd = new PrintDocument();
            if (!string.IsNullOrEmpty(printerName)) pd.PrinterSettings.PrinterName = printerName;

            int labelIndex = 0;
            // 4 etiquetas por pagina, 2 columnas x 2 filas
            int cols = 2, rows = 2;
            int perPage = cols * rows;

            pd.PrintPage += (sender, e) =>
            {
                float labelW = e.PageBounds.Width / cols;
                float labelH = e.PageBounds.Height / rows;

                for (int i = 0; i < perPage && labelIndex < labels.Count; i++, labelIndex++)
                {
                    int col = i % cols;
                    int row = i / cols;
                    float x = col * labelW + 10;
                    float y = row * labelH + 10;

                    var lbl = labels[labelIndex];
                    using (var bmp = GenerateBarcodeImage(lbl.Barcode, (int)(labelW - 20), (int)(labelH - 40), lbl.ProductName))
                        e.Graphics.DrawImage(bmp, x, y + 18, labelW - 20, labelH - 40);

                    // Texto encima del codigo
                    using (var font = new Font("Arial", 7, FontStyle.Bold))
                    {
                        e.Graphics.DrawString(lbl.ProductName ?? lbl.Barcode, font, Brushes.Black, x, y);
                        if (!string.IsNullOrEmpty(lbl.ProductCode))
                            e.Graphics.DrawString($"Cod: {lbl.ProductCode}", font, Brushes.Black, x, y + 10);
                    }
                }
                e.HasMorePages = labelIndex < labels.Count;
            };

            pd.Print();
        }

        public static void ShowPrintPreview(List<BarcodeLabel> labels)
        {
            var pd = new PrintDocument();
            int labelIndex = 0;
            int cols = 2, rows = 2;
            int perPage = cols * rows;

            pd.PrintPage += (sender, e) =>
            {
                float labelW = e.PageBounds.Width / cols;
                float labelH = e.PageBounds.Height / rows;

                for (int i = 0; i < perPage && labelIndex < labels.Count; i++, labelIndex++)
                {
                    int col = i % cols;
                    int row = i / cols;
                    float x = col * labelW + 10;
                    float y = row * labelH + 10;
                    var lbl = labels[labelIndex];
                    using (var bmp = GenerateBarcodeImage(lbl.Barcode, (int)(labelW - 20), (int)(labelH - 40), lbl.ProductName))
                        e.Graphics.DrawImage(bmp, x, y + 18, labelW - 20, labelH - 40);
                    using (var font = new Font("Arial", 7, FontStyle.Bold))
                    {
                        e.Graphics.DrawString(lbl.ProductName ?? lbl.Barcode, font, Brushes.Black, x, y);
                        if (!string.IsNullOrEmpty(lbl.ProductCode))
                            e.Graphics.DrawString($"Cod: {lbl.ProductCode}", font, Brushes.Black, x, y + 10);
                    }
                }
                e.HasMorePages = labelIndex < labels.Count;
            };

            var preview = new System.Windows.Forms.PrintPreviewDialog { Document = pd };
            preview.ShowDialog();
        }
    }

    public class BarcodeLabel
    {
        public string Barcode { get; set; }
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public int Copies { get; set; } = 1;
    }
}
