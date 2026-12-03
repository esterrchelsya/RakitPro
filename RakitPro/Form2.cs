using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RakitPro
{
    public partial class Form2 : Form
    {
        private BindingList<OrderBuild> orders = new BindingList<OrderBuild>();
        private BindingList<ComponentItem> componentItems = new BindingList<ComponentItem>();
        private bool isSubmitted = false;
        public Form2()
        {
            InitializeComponent();
            this.FormClosing += Form2_FormClosing;

            dataGridView1.CellFormatting += DataGridView1_CellFormatting;
            dataGridView2.CellFormatting += DataGridView2_CellFormatting;
            dataGridView1.CellClick += DataGridView1_CellClick;
            dataGridView1.CellValueChanged += DataGridView1_CellValueChanged;
        }

        private void DataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            int currentSelectedOrder = dataGridView1.CurrentRow == null ? 0 : (dataGridView1.CurrentRow.DataBoundItem as OrderBuild).OrderID;
            dataGridView2.DataSource = componentItems.Where(x => x.OrderID == currentSelectedOrder).ToList();
        }

        private void Form2_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (isSubmitted)
            {
                return;
            }
            var confirmation = MessageBox.Show("Any unsave progress will be lost! Are you sure you want to quit?",
                "Warning", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);

            if (confirmation == DialogResult.Cancel || confirmation == DialogResult.No)
            {
                e.Cancel = true;
            }
        }

        private void DataGridView1_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            OnLoad(EventArgs.Empty);
            UpdatePrice();
        }

        private void DataGridView2_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex >= 0 && dataGridView2.Rows[e.RowIndex].DataBoundItem is ComponentItem component)
            {
                if (removeComponent != null && e.ColumnIndex == removeComponent.Index)
                {
                    e.Value = "Remove";
                }
                if (quantityDataGridViewTextBoxColumn != null && e.ColumnIndex == quantityDataGridViewTextBoxColumn.Index)
                {
                    e.CellStyle.BackColor = Color.Yellow;
                }
            }
        }
                                                                    
        private void DataGridView1_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex >= 0 && dataGridView1.Rows[e.RowIndex].DataBoundItem is OrderBuild order)
            {
                if (removeOrder != null && e.ColumnIndex == removeOrder.Index)
                {
                    e.Value = "Remove";
                }
                if (quantityDataGridViewTextBoxColumn1 != null && e.ColumnIndex == quantityDataGridViewTextBoxColumn1.Index)
                {
                    e.CellStyle.BackColor = Color.Yellow;
                }
            }
        }

        void UpdatePrice()
        {
            decimal totalPrice = 0;

            foreach (var data in componentItems)
            {
                data.SubTotal = data.Price * data.Quantity;
            }

            foreach (var data in orders)
            {
                data.Price = 0;
                var item = componentItems.Where(x => x.OrderID == data.OrderID).ToList();
                item.ForEach(x =>
                {
                    data.Price += x.SubTotal;
                });
                totalPrice += data.Price * data.Quantity;
            }

            var total = totalPrice.ToString("C", new CultureInfo("id-ID"));
            label3.Text = $"Total: {total}";
        }

        private void groupBox1_Enter(object sender, EventArgs e)
        {

        }

        private string GenerateOrderCode(DateTime orderDate, RakitProEntities db)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var rng = new Random();
            string code;

            do
            {
                string rand6 = new string(Enumerable.Range(0, 6)
                    .Select(_ => chars[rng.Next(chars.Length)]).ToArray());
                code = $"RP-{orderDate:yyMMdd-HHmmss}-{rand6}";
            } while (db.BuildOrder.Any(o => o.buildOrderCode == code));

            return code;
        }

        private void button4_Click(object sender, EventArgs e)
        {
            string name = textBox1.Text.Trim();
            string phone = textBox2.Text.Trim();

            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("Customer name is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox1.Focus();
                return;
            }
            if (string.IsNullOrEmpty(phone) ||
                !phone.All(char.IsDigit) ||
                !phone.StartsWith("08") ||
                phone.Length < 10 || phone.Length > 13)
            {
                MessageBox.Show("Phone number must contain digits only, start with “08”, and be between 10 and 13 digits long!", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox2.Focus();
                return;
            }
            try
            {
                UpdatePrice();
                DateTime now = DateTime.Now;
                decimal grandTotal = orders.Sum(o => (decimal)o.Price * (decimal)o.Quantity);

                using (var db = new RakitProEntities())
                {
                    string orderCode = GenerateOrderCode(now, db);
                    var newOrder = new BuildOrder
                    {
                        buildOrderCode = orderCode,
                        customerName = name,
                        customerPhone = phone,
                        totalPrice = grandTotal,
                        orderDate = now
                    };
                    db.BuildOrder.Add(newOrder);
                    db.SaveChanges();

                    foreach (var build in orders)
                    {
                        var newBuild = new OrderBuilds
                        {
                            buildOrderID = newOrder.buildOrderID,
                            buildType = build.Type,
                            quantity = (int)build.Quantity,
                            subtotal = build.Price
                        };
                        db.OrderBuilds.Add(newBuild);
                        db.SaveChanges();

                        var comps = componentItems.Where(c => c.OrderID == build.OrderID).ToList();
                        foreach (var comp in comps)
                        {
                            var dbComp = db.Component.FirstOrDefault(x => x.componentName == comp.Name);
                            int compId = dbComp != null ? dbComp.componentID : comp.ComponentID;

                            db.BuildComponents.Add(new BuildComponents
                            {
                                orderBuildsID = newBuild.orderBuildsID,
                                componentID = compId,
                                quantity = comp.Quantity,
                                unitPrice = comp.Price
                            });
                        }
                    }
                    db.SaveChanges();
                    label4.Text = $"Order Code: {orderCode}";
                    label4.Visible = true;

                    isSubmitted = true;
                    textBox1.ReadOnly = true;
                    textBox2.ReadOnly = true;
                    button1.Enabled = false;
                    button2.Enabled = false;
                    button3.Enabled = false;
                    dataGridView1.ReadOnly = true;
                    dataGridView2.ReadOnly = true;
                    button4.Text = "Back to Home";
                    button4.Click -= button4_Click;
                    button4.Click += (s, args) => { this.Close(); };
                    MessageBox.Show("Order successfully submitted!");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to submit order.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                
            }
        }

        private void Form2_Load(object sender, EventArgs e)
        {
            
            dataGridView1.DataSource = orders;
            int currentSelectedOrder = dataGridView1.CurrentRow == null ? 0 : (dataGridView1.CurrentRow.DataBoundItem as OrderBuild).OrderID;
            dataGridView2.DataSource = componentItems.Where(x => x.OrderID == currentSelectedOrder).ToList();
            UpdatePrice();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            int orderID = orders.Count == 0 ? 0 : orders.Count + 1;
            orders.Add(new OrderBuild
            {
                OrderID = orderID,
                No = orders.Count + 1,
                Type = "Office PC",
                Quantity = 1,
                Price = 17250000
            });
            componentItems.Add(new ComponentItem
            {
                ComponentID = componentItems.Count + 1,
                Category = "Service",
                Name = "Standard Assembly",
                Quantity = 1,
                Price = 150000,
                SubTotal = 150000,
                OrderID = orderID
            });
            OnLoad(EventArgs.Empty);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            int orderID = orders.Count == 0 ? 0 : orders.Count + 1;
            orders.Add(new OrderBuild
            {
                OrderID = orderID,
                No = orders.Count + 1,
                Type = "Gaming PC",
                Quantity = 1,
                Price = 17500000,
            });
            componentItems.Add(new ComponentItem
            {
                ComponentID = componentItems.Count + 1,
                Category = "Service",
                Name = "Pro Assembly & Cable Management",
                Quantity = 1,
                Price = 350000,
                SubTotal = 350000,
                OrderID = orderID
            });
            OnLoad(EventArgs.Empty);
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow == null) return;

            int currentSelectedOrder = (dataGridView1.CurrentRow.DataBoundItem as OrderBuild).OrderID;
            var f = new Form3(currentSelectedOrder, componentItems);
            f.ShowDialog();
            OnLoad(EventArgs.Empty);
            UpdatePrice();
        }

        private void button5_Click(object sender, EventArgs e)
        {

        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && removeOrder != null && e.ColumnIndex == removeOrder.Index)
            {
                var selectedOrder = dataGridView1.Rows[e.RowIndex].DataBoundItem as OrderBuild;
                if (selectedOrder != null)
                {
                    var related = componentItems.Where(x => x.OrderID == selectedOrder.OrderID).ToList();
                    foreach (var com in related)
                    {
                        componentItems.Remove(com);
                    }
                    orders.Remove(selectedOrder);
                    OnLoad(EventArgs.Empty);
                    UpdatePrice();
                }
            }
        }

        private void dataGridView2_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && removeComponent != null && e.ColumnIndex == removeComponent.Index)
            {
                var selectedComponent = dataGridView2.Rows[e.RowIndex].DataBoundItem as ComponentItem;
                if (selectedComponent != null)
                {
                    componentItems.Remove(selectedComponent);
                    OnLoad(EventArgs.Empty);
                    UpdatePrice();
                }
            }
        }
    }
}
