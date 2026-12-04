using System;
using System.Windows.Forms;

namespace Ollie.Demo
{
    internal static class Dump
    {
        public static void Run()
        {
            using var form = new DemoForm();
            form.Show();
            Application.DoEvents();

            Console.WriteLine($"form {form.ClientSize}");

            foreach (Control child in form.Controls)
                Console.WriteLine($"  {child.GetType().Name,-12} dock={child.Dock,-6} bounds={child.Bounds}");

            form.Hide();
        }
    }
}
