using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RakitPro
{
    public partial class Form3 : Form
    {
        private RakitProEntities db = new RakitProEntities();
        private readonly BindingList<ComponentItem> _components = new BindingList<ComponentItem>();
        private int _id = 0;
        public Form3(int id, BindingList<ComponentItem> components)
        {
            InitializeComponent();

            this._id = id;
            this._components = components;
            comboBox1.SelectedIndexChanged += ComboBox1_SelectedIndexChanged;
            comboBox2.SelectedIndexChanged += ComboBox2_SelectedIndexChanged;
        }

        private void ComboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox2.SelectedItem is Component comp)
            {
                textBox1.Text = comp.price.ToString("0");

            }else
            {
                textBox1.Text = "0";
            }
        }

        private void ComboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox1.SelectedItem is Category selectedCategory)
            {
                var components = db.Component.Where(c => c.categoryID == selectedCategory.categoryID).ToList();

                comboBox2.DisplayMember = "componentName";
                comboBox2.ValueMember = "componentID";
                comboBox2.DataSource = components;

                if (selectedCategory.isSingleUnit)
                {
                    numericUpDown1.Value = 1;
                    numericUpDown1.Enabled = false;
                }
                else
                {
                    numericUpDown1.Enabled = true;
                    if (numericUpDown1.Value < 1)
                        numericUpDown1.Value = 1;
                }
            } 
        }

        private void Form3_Load(object sender, EventArgs e)
        {
            textBox1.ReadOnly = true;
            var categories = db.Category.Where(c => c.categoryName != "Service").ToList();

            categoryBindingSource.DataSource = categories;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (!(comboBox1.SelectedItem is Category category) ||
                !(comboBox2.SelectedItem is Component component))
            {
                MessageBox.Show("Please select a category and component.");
                return;
            }

            int qty = (int)numericUpDown1.Value;
            if (qty <= 0)
            {
                MessageBox.Show("Quantity must be greater than 0!");
                return;
            }

            if (category.isSingleUnit)
            {
                qty =1;
                var existingItem = _components.FirstOrDefault(c => c.OrderID == _id && c.Category == category.categoryName);
                if (existingItem != null)
                {
                    var dialogResult = MessageBox.Show($"The component for category '{category.categoryName}' has already been added. You cannot add more than one. Replace it?", "Component Already Added", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    
                    if (dialogResult == DialogResult.No)
                    {
                        return;
                    }
                    _components.Remove(existingItem);
                }
                _components.Add(new ComponentItem
                {
                    ComponentID = component.componentID,
                    Category = category.categoryName,
                    Name = component.componentName,
                    Quantity = 1,
                    Price = component.price,
                    SubTotal = component.price,
                    OrderID = _id
                });
            } else
            {
                var existingItem = _components.FirstOrDefault(c => c.OrderID == _id && c.ComponentID == component.componentID);
                if (existingItem != null)
                {
                    existingItem.Quantity += qty;
                    existingItem.SubTotal = existingItem.Quantity * existingItem.Price;
                } else
                {
                    _components.Add(new ComponentItem
                    {
                        ComponentID = component.componentID,
                        Category = category.categoryName,
                        Name = component.componentName,
                        Quantity = qty,
                        Price = component.price,
                        SubTotal = qty * component.price,
                        OrderID = _id
                    });
                }
            }
            this.Close();
        }
    }
}
