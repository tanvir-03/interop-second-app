//using System;
//using System.Collections.Generic;
//using System.ComponentModel;
//using System.Data;
//using System.Drawing;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using System.Windows.Forms;

//namespace ProductManagerUI
//{
//    public partial class DiscountDialog : Form
//    {
//        public DiscountDialog()
//        {
//            InitializeComponent();
//        }
//    }
//}

using System;
using System.Windows.Forms;
using BusinessLogicWrapper;

namespace ProductManagerUI
{
    public partial class DiscountDialog : Form
    {
        public DiscountDialog(DiscountCalculatorWrapper calc, ManagedProduct product)
        {
            this.Text = $"Discount Calculator - {product.Name}";
            this.Size = new System.Drawing.Size(500, 400);
            this.StartPosition = FormStartPosition.CenterParent;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20) };

            // Product info
            layout.Controls.Add(new Label { Text = $"Product: {product.Name}", Font = new System.Drawing.Font("Segoe UI", 12, System.Drawing.FontStyle.Bold) }, 0, 0);
            layout.Controls.Add(new Label { Text = $"Base Price: {product.BasePrice:C}" }, 0, 1);
            layout.Controls.Add(new Label { Text = $"Stock Available: {product.StockQuantity}" }, 0, 2);

            // Quantity input
            var qtyPanel = new FlowLayoutPanel { Dock = DockStyle.Fill };
            qtyPanel.Controls.Add(new Label { Text = "Quantity:", Width = 80, TextAlign = System.Drawing.ContentAlignment.MiddleLeft });
            var numQty = new NumericUpDown { Minimum = 1, Maximum = product.StockQuantity, Value = 1, Width = 80 };
            qtyPanel.Controls.Add(numQty);

            var chkLoyalty = new CheckBox { Text = "Loyalty Customer (10% off)", Checked = false };
            qtyPanel.Controls.Add(chkLoyalty);

            layout.Controls.Add(qtyPanel, 0, 3);

            // Results display
            var grpResults = new GroupBox { Text = "Calculation Results", Dock = DockStyle.Fill, Height = 150 };
            var lblResults = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                Font = new System.Drawing.Font("Consolas", 10)
            };
            grpResults.Controls.Add(lblResults);
            layout.Controls.Add(grpResults, 0, 4);

            // Calculate button
            var btnCalc = new Button
            {
                Text = "Calculate Discount",
                Dock = DockStyle.Top,
                Height = 40,
                BackColor = System.Drawing.Color.SteelBlue,
                ForeColor = System.Drawing.Color.White,
                FlatStyle = FlatStyle.Flat
            };

            btnCalc.Click += (s, e) =>
            {
                try
                {
                    int qty = (int)numQty.Value;
                    bool loyalty = chkLoyalty.Checked;

                    var result = calc.CalculateDiscount(product, qty, loyalty);

                    lblResults.Text =
                        $"Original Total:     {result.OriginalPrice,15:C}\n" +
                        $"Discount Amount:    {result.DiscountAmount,15:C}\n" +
                        $"Discount %:         {result.DiscountPercentage,15:F2}%\n" +
                        $"Final Price:        {result.DiscountedPrice,15:C}\n" +
                        $"Savings:            {result.SavingsAmount,15:C}\n" +
                        $"Applied Rule:       {result.AppliedRule,15}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Calculation error: {ex.Message}", "Error");
                }
            };

            layout.Controls.Add(btnCalc, 0, 5);

            this.Controls.Add(layout);
        }
    }
}
