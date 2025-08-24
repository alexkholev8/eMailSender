using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace eMailSender
{
    class Program
    {
        [DllImport("kernel32.dll")]
        static extern IntPtr GetConsoleWindow();
        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        
        protected internal static readonly bool msgBox = true;
        protected internal static readonly bool consol = false;

        private const string CAPTION = "eMailSender Application Error";
        private const string COMMAND_LINE_ERROR = "Command line is wrong or not defined!";
        private const int SW_HIDE = 0;
        private const int SW_SHOW = 5;

        static void Main(string[] args)
        {
            int lineCode = (args == null || args.Length == 0) ? 0 : Convert.ToInt32(args[0]);
            // ADDED ON 15/10/2013 : ///////
            if (!consol)
            {
                var handle = GetConsoleWindow();
                // Hide
                if (handle != null)
                    ShowWindow(handle, SW_HIDE);
                // Show
                //ShowWindow(handle, SW_SHOW);
            }
            // END ADDED ///////////////////
            if (lineCode > 0)
            {
                MailSender mailsender = new MailSender(lineCode);
                if (mailsender != null)
                {
                    mailsender.CleanupOldAttachments(); // added on 08/12/2014
                    mailsender.SendEmail();
                }
                GC.Collect();
                mailsender = null;
            }
            // condition added on 13/01/2022 : 
            else if (lineCode < 0)
            {
                if (args.Length != 3)
                {
                    if (consol)
                    {
                        Console.WriteLine(COMMAND_LINE_ERROR);
                        Console.Read();
                    }
                    if (msgBox)
                    {
                        ShowMessageBox(COMMAND_LINE_ERROR);
                    }
                }
                else
                {
                    string DSN      = args[1].ToString().Trim();
                    string EmailTo  = args[2].ToString().Trim();
                    MailSender mailsender = new MailSender(DSN, EmailTo);
                    if (mailsender != null)
                    {
                        mailsender.CleanupOldAttachments();
                        mailsender.SendEmail(DSN);
                    }
                    GC.Collect();
                    mailsender = null;
                }
            }
            else
            {
                if (consol)
                {
                    Console.WriteLine(COMMAND_LINE_ERROR);
                    Console.Read();
                }
                if (msgBox)
                {
                    ShowMessageBox(COMMAND_LINE_ERROR);
                }
            }
        }

        public static DialogResult ShowMessageBox(string message) 
        {   
            DialogResult result = MessageBox.Show(null, message, CAPTION,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning, // None
                MessageBoxDefaultButton.Button1,
                MessageBoxOptions.DefaultDesktopOnly/*ServiceNotification*/);

            return result;
        }
    }
}
