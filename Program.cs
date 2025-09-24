using System;
using System.Windows.Forms;
using DichotomyFinder;

namespace DicotomyMinimizer
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MinFinderForm());
        }
    }
}
