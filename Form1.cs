using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ELEKTRİKARGE_İKA_
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }
        bool işlem = false;
        bool hataMesajıGösterildi = false;
        Form2 ika;

        private void timer1_Tick(object sender, EventArgs e)
        {
            if (!işlem)
            {
                this.Opacity += 0.009;
            }
            if (this.Opacity == 1.0)
            {
                işlem = true;
            }
            if (işlem)
            {
                this.Opacity -= 0.009;
                if (this.Opacity == 0)
                {
                    if (ika== null || ika.IsDisposed)
                    {
                        ika = new Form2();
                        ika.Show();
                    }
                    
                    timer1.Enabled = false;
                }
            }
        }
    }
}
