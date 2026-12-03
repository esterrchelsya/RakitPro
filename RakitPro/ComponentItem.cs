using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RakitPro
{
    public class ComponentItem
    {
        public int ComponentID { get; set; }
        public string Category { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal SubTotal { get; set; }
        public int OrderID { get; set; }
    }
}
