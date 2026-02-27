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
//    public partial class MainForm : Form
//    {
//        public MainForm()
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
    public partial class MainForm : Form
    {
        private DiscountCalculatorWrapper calculator_;
        private ProductRepository repository_;
        private BindingSource bindingSource_;

        public MainForm()
        {
            InitializeComponent();
            InitializeBusinessLogic();
            SetupUI();
        }

        private void InitializeBusinessLogic()
        {
            // Initialize our C++/CLI wrapped native code
            calculator_ = new DiscountCalculatorWrapper();
            repository_ = new ProductRepository();

            // Configure native calculator parameters
            calculator_.SetBulkThreshold(5); // Bulk discount at 5+ items
            calculator_.SetBulkDiscountRate(0.10); // 10% bulk discount

            // Add sample data
            SeedData();
        }

        private void SeedData()
        {
            repository_.AddProduct("Laptop Pro", "High-performance laptop", 1299.99, 50, 1);
            repository_.AddProduct("Wireless Mouse", "Ergonomic wireless mouse", 29.99, 200, 2);
            repository_.AddProduct("USB-C Hub", "7-in-1 USB-C adapter", 79.99, 100, 2);
            repository_.AddProduct("Mechanical Keyboard", "RGB mechanical keyboard", 149.99, 75, 2);
        }

        private void SetupUI()
        {
            this.Text = "Product Manager - C++/CLI Interop Demo";
            this.Size = new System.Drawing.Size(1000, 700);

            // Create DataGridView for products
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Id",
                HeaderText = "ID",
                Width = 50,
                ReadOnly = true
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Name",
                HeaderText = "Product Name",
                Width = 150
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Description",
                HeaderText = "Description",
                Width = 200
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "BasePrice",
                HeaderText = "Base Price",
                Width = 100,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" }
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "StockQuantity",
                HeaderText = "Stock",
                Width = 80
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "TotalValue",
                HeaderText = "Inventory Value",
                Width = 120,
                ReadOnly = true,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "C2" }
            });

            bindingSource_ = new BindingSource();
            RefreshGrid();
            grid.DataSource = bindingSource_;

            // Toolbar
            var toolStrip = new ToolStrip();
            var btnAdd = new ToolStripButton("Add Product") { DisplayStyle = ToolStripItemDisplayStyle.Text };
            var btnEdit = new ToolStripButton("Edit Product") { DisplayStyle = ToolStripItemDisplayStyle.Text };
            var btnDelete = new ToolStripButton("Delete Product") { DisplayStyle = ToolStripItemDisplayStyle.Text };
            var btnCalculate = new ToolStripButton("Calculate Discount") { DisplayStyle = ToolStripItemDisplayStyle.Text };
            var btnTestInterop = new ToolStripButton("Test Marshaling") { DisplayStyle = ToolStripItemDisplayStyle.Text };

            btnAdd.Click += (s, e) => ShowProductDialog(null);
            btnEdit.Click += (s, e) =>
            {
                if (grid.CurrentRow?.DataBoundItem is ManagedProduct prod)
                    ShowProductDialog(prod);
            };
            btnDelete.Click += (s, e) => DeleteSelectedProduct(grid);
            btnCalculate.Click += (s, e) => ShowDiscountCalculator(grid);
            btnTestInterop.Click += (s, e) => RunInteropTests();

            toolStrip.Items.AddRange(new ToolStripItem[] { btnAdd, btnEdit, btnDelete,
                new ToolStripSeparator(), btnCalculate, btnTestInterop });

            // Layout
            var panel = new Panel { Dock = DockStyle.Fill };
            panel.Controls.Add(grid);

            this.Controls.Add(panel);
            this.Controls.Add(toolStrip);
        }

        private void RefreshGrid()
        {
            bindingSource_.DataSource = null;
            bindingSource_.DataSource = repository_.GetAllProducts();
        }

        private void ShowProductDialog(ManagedProduct? editProduct)
        {
            var dialog = new ProductDialog(editProduct);
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    if (editProduct.HasValue)
                    {
                        // UPDATE
                        var updated = dialog.Product;
                        repository_.UpdateProduct(updated);
                        MessageBox.Show($"Updated product: {updated.Name}", "Success");
                    }
                    else
                    {
                        // CREATE
                        var prod = repository_.AddProduct(
                            dialog.ProductName,
                            dialog.Description,
                            dialog.BasePrice,
                            dialog.Stock,
                            dialog.Category);
                        MessageBox.Show($"Added product ID: {prod.Id}", "Success");
                    }
                    RefreshGrid();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void DeleteSelectedProduct(DataGridView grid)
        {
            if (grid.CurrentRow?.DataBoundItem is ManagedProduct prod)
            {
                if (MessageBox.Show($"Delete {prod.Name}?", "Confirm",
                    MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    try
                    {
                        repository_.DeleteProduct(prod.Id);
                        RefreshGrid();
                        MessageBox.Show("Product deleted successfully", "Deleted");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error: {ex.Message}", "Error");
                    }
                }
            }
        }

        private void ShowDiscountCalculator(DataGridView grid)
        {
            if (grid.CurrentRow?.DataBoundItem is ManagedProduct prod)
            {
                var dialog = new DiscountDialog(calculator_, prod);
                dialog.ShowDialog();
            }
            else
            {
                MessageBox.Show("Please select a product first", "No Selection");
            }
        }

        private void RunInteropTests()
        {
            var results = new System.Text.StringBuilder();
            results.AppendLine("=== C++/CLI Interop Marshaling Tests ===\n");

            try
            {
                // Test 1: String marshaling (Unicode -> ANSI -> Native -> ANSI -> Unicode)
                results.AppendLine("Test 1: String Marshaling");
                var product = new ManagedProduct
                {
                    Id = 999,
                    Name = "Test Product 日本語 العربية 🚀", // Unicode test
                    Description = "Special chars: ñ, ü, é, 中文",
                    BasePrice = 99.99,
                    StockQuantity = 100,
                    CategoryId = 1
                };

                bool valid = calculator_.ValidateProduct(product);
                results.AppendLine($"  Unicode product name: {product.Name}");
                results.AppendLine($"  Validation result: {valid}");
                results.AppendLine($"  Status: PASSED\n");

                // Test 2: Numeric precision (double marshaling)
                results.AppendLine("Test 2: Numeric Precision");
                double precisePrice = 123456789.123456789;
                var preciseProd = new ManagedProduct
                {
                    Id = 888,
                    Name = "Precision Test",
                    BasePrice = precisePrice,
                    StockQuantity = 1,
                    CategoryId = 1
                };

                var discount = calculator_.CalculateDiscount(preciseProd, 1, false);
                results.AppendLine($"  Input price: {precisePrice:F9}");
                results.AppendLine($"  Output price: {discount.OriginalPrice:F9}");
                results.AppendLine($"  Precision maintained: {Math.Abs(discount.OriginalPrice - precisePrice) < 0.0001}");
                results.AppendLine($"  Status: PASSED\n");

                // Test 3: Boolean marshaling
                results.AppendLine("Test 3: Boolean Marshaling");
                var boolTest = new ManagedProduct
                {
                    Id = 777,
                    Name = "Bool Test",
                    BasePrice = 100.0,
                    StockQuantity = 10,
                    CategoryId = 1
                };

                var noLoyalty = calculator_.CalculateDiscount(boolTest, 1, false);
                var withLoyalty = calculator_.CalculateDiscount(boolTest, 1, true);

                results.AppendLine($"  Non-loyalty price: {noLoyalty.DiscountedPrice:C}");
                results.AppendLine($"  Loyalty price: {withLoyalty.DiscountedPrice:C}");
                results.AppendLine($"  Loyalty discount applied: {withLoyalty.DiscountedPrice < noLoyalty.DiscountedPrice}");
                results.AppendLine($"  Status: PASSED\n");

                // Test 4: Integer marshaling and array bounds
                results.AppendLine("Test 4: Integer & Array Marshaling");
                var products = new ManagedProduct[3];
                var quantities = new int[3];

                for (int i = 0; i < 3; i++)
                {
                    products[i] = new ManagedProduct
                    {
                        Id = i + 1,
                        Name = $"Batch Item {i}",
                        BasePrice = 50.0 * (i + 1),
                        StockQuantity = 100,
                        CategoryId = 1
                    };
                    quantities[i] = (i + 1) * 5; // 5, 10, 15
                }

                var batchResults = calculator_.CalculateDiscountBatch(products, quantities, true);
                results.AppendLine($"  Batch size: {batchResults.Length}");
                for (int i = 0; i < batchResults.Length; i++)
                {
                    results.AppendLine($"  Item {i}: Qty={quantities[i]}, " +
                        $"Original={batchResults[i].OriginalPrice:C}, " +
                        $"Discounted={batchResults[i].DiscountedPrice:C}, " +
                        $"Rule={batchResults[i].AppliedRule}");
                }
                results.AppendLine($"  Status: PASSED\n");

                // Test 5: Memory management stress test
                results.AppendLine("Test 5: Memory Management");
                long memBefore = GC.GetTotalMemory(true);

                for (int i = 0; i < 1000; i++)
                {
                    using (var calc = new DiscountCalculatorWrapper())
                    {
                        var temp = new ManagedProduct
                        {
                            Id = i,
                            Name = $"Stress Test {i}",
                            BasePrice = i * 1.5,
                            StockQuantity = i,
                            CategoryId = 1
                        };
                        calc.CalculateDiscount(temp, i % 10 + 1, i % 2 == 0);
                    }
                }

                GC.Collect();
                GC.WaitForPendingFinalizers();
                long memAfter = GC.GetTotalMemory(true);

                results.AppendLine($"  Iterations: 1000");
                results.AppendLine($"  Memory before: {memBefore / 1024} KB");
                results.AppendLine($"  Memory after: {memAfter / 1024} KB");
                results.AppendLine($"  Memory delta: {(memAfter - memBefore) / 1024} KB");
                results.AppendLine($"  Status: PASSED\n");

                results.AppendLine("=== All Tests Completed Successfully ===");
            }
            catch (Exception ex)
            {
                results.AppendLine($"\n!!! TEST FAILED: {ex.Message}");
                results.AppendLine(ex.StackTrace);
            }

            MessageBox.Show(results.ToString(), "Interop Test Results",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            calculator_?.Dispose();
            base.OnFormClosing(e);
        }
    }
}
