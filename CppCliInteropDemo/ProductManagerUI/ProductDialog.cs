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
//    public partial class ProductDialog : Form
//    {
//        public ProductDialog()
//        {
//            InitializeComponent();
//        }
//    }
//}

using System.Windows.Forms;
using BusinessLogicWrapper;

namespace ProductManagerUI
{
    // Supporting dialog forms
    public partial class ProductDialog : Form
    {
        public string ProductName => txtName.Text;
        public string Description => txtDesc.Text;
        public double BasePrice => double.TryParse(txtPrice.Text, out double p) ? p : 0;
        public int Stock => int.TryParse(txtStock.Text, out int s) ? s : 0;
        public int Category => int.TryParse(txtCategory.Text, out int c) ? c : 0;
        public ManagedProduct Product { get; private set; }

        private TextBox txtName, txtDesc, txtPrice, txtStock, txtCategory;

        public ProductDialog(ManagedProduct? editProduct)
        {
            this.Text = editProduct.HasValue ? "Edit Product" : "Add Product";
            this.Size = new System.Drawing.Size(400, 300);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            txtName = AddRow(layout, "Name:", 0);
            txtDesc = AddRow(layout, "Description:", 1);
            txtPrice = AddRow(layout, "Base Price:", 2);
            txtStock = AddRow(layout, "Stock Quantity:", 3);
            txtCategory = AddRow(layout, "Category ID:", 4);

            if (editProduct.HasValue)
            {
                var p = editProduct.Value;
                txtName.Text = p.Name;
                txtDesc.Text = p.Description;
                txtPrice.Text = p.BasePrice.ToString();
                txtStock.Text = p.StockQuantity.ToString();
                txtCategory.Text = p.CategoryId.ToString();
                Product = p; // Preserve ID for update
            }

            var btnPanel = new Panel { Dock = DockStyle.Bottom, Height = 40 };
            var btnOK = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Location = new System.Drawing.Point(200, 8)
            };
            var btnCancel = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                Location = new System.Drawing.Point(280, 8)
            };

            btnPanel.Controls.AddRange(new Control[] { btnOK, btnCancel });
            this.Controls.Add(layout);
            this.Controls.Add(btnPanel);

            this.AcceptButton = btnOK;
            this.CancelButton = btnCancel;
        }

        private TextBox AddRow(TableLayoutPanel layout, string label, int row)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(new Label { Text = label, Anchor = AnchorStyles.Right }, 0, row);
            var txt = new TextBox { Dock = DockStyle.Fill };
            layout.Controls.Add(txt, 1, row);
            return txt;
        }
    }
}

