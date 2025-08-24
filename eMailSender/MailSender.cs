using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Net;
using System.Runtime;
using System.Net.Mail;
using System.Net.Mime;
using System.Net.Security;
using System.IO;
using System.Reflection;
using System.Diagnostics;

namespace eMailSender
{
    class MailSender
    {
#region fields
        //private int lineCode;
        private const string SUCCESS = "OK";
        private const string FAILURE = "ERROR: ";
        private const int TO_MILSEC = 60000;
        private const string NOT_FOUND_ERROR = "Email data are not found in the Database";
        // added on 08/12/2014 : //////////////////////////////////////////////////////////////////
        private const string FILE_TEMPLATE  = "A*";
        private const string FILE_EXTENSION = ".pdf";
        private const char BACKSLASH = '\\';
        // end added //////////////////////////////////////////////////////////////////////////////

        enum SmtpTimeout
        { 
            Default = 100000,
            Minimum = 60000,    // (1 min)
            Recommd = 300000,   // (5 min)
            Average = 600000,   // (10 min)
            Maximum = 1800000   // (30 min)
        }
#endregion fields

#region accessors
        public int LineCode
        {
            get;
            set;
        }

        // added on 13/01/2022 : //
        public string DSN
        {
            get;
            set;
        }
        // end added on 13/01/2022 

        // added on 15/02/2022
        public string EmailTo
        {
            get;
            set;
        }
        // end added on 15/02/2022
#endregion accessors

        public MailSender()
        {

        }

        public MailSender(int lineCode)
        {
            LineCode = lineCode;
        }

        // new overloaded added on 13/01/2022 : //////
        // corrected / extended on 15/02/2022 : //////
        public MailSender(string dsn, string email_to)
        {
            DSN = dsn;
            EmailTo = email_to;
            LineCode = -1;
        }
        // end new overloaded added on 13/01/2022 ////     

        public void SendEmail()
        {
            string connStr = DataLayer.GetConnectionString();
            EmailData emailData = DataLayer.GetEmailDataFromDb(connStr, LineCode);
            if (emailData == null)
            {
                if (Program.consol)
                {
                    Console.Write(NOT_FOUND_ERROR);
                    Console.Read();
                }
                if (Program.msgBox)
                {
                    Program.ShowMessageBox(NOT_FOUND_ERROR);
                }
                return;
            }
            string emailStatus = OnSendEmail(emailData);
            string status = DataLayer.SetEmailStatus(connStr, LineCode, emailStatus);
            if (string.IsNullOrEmpty(status))
                status = SUCCESS;
            else
            {
                status = "Failed to set Email Status:\n" + status;
                if (Program.consol)
                {
                    Console.WriteLine(status);
                    Console.Read();
                }
                if (Program.msgBox)
                {
                    Program.ShowMessageBox(status);
                }
            }
        }

        // overloaded function added on 16/01/2022 : /////////////////////
        public void SendEmail(string DSN)
        {
            string connStr = DataLayer.GetConnectionString(DSN);
            EmailData emailData = DataLayer.GetEmailDataFromDb(connStr, EmailTo);
            if (emailData == null)
            {
                if (Program.consol)
                {
                    Console.Write(NOT_FOUND_ERROR);
                    Console.Read();
                }
                if (Program.msgBox)
                {
                    Program.ShowMessageBox(NOT_FOUND_ERROR);
                }
                return;
            }
            string status = OnSendEmail(emailData);
            if (string.IsNullOrEmpty(status) || status == SUCCESS)  // condition extended on 16/01/2022  
                status = SUCCESS;
            else
            {
                status = "Failed to send Email:\n" + status;
                if (Program.consol)
                {
                    Console.WriteLine(status);
                    Console.Read();
                }
                if (Program.msgBox)
                {
                    Program.ShowMessageBox(status);
                }
            }
        }
        // end overloaded function added on 16/01/2022 ///////////////////

        private string OnSendEmail(EmailData emailData)
         {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;  // added on 20/12/2022
            string status = string.Empty;
            string display = emailData.SenderEmail;
            
            //Mail Message
            MailMessage message = new MailMessage();
            //Mail Address
            message.From = new MailAddress(emailData.SenderEmail, display, System.Text.Encoding.UTF8);
            message.Sender = new MailAddress(emailData.SenderEmail, display, System.Text.Encoding.UTF8); // OPTIONAL
            //message.ReplyTo = new MailAddress(emailData.SenderEmail);
            //receiver email id
            foreach (string address in emailData.RecEmailAddress)
            {
                if (!string.IsNullOrEmpty(address.Trim()))
                    message.To.Add(address.Trim());
            }
            // CC - NOT USED

            //subject of the email
            try
            {
                message.Subject = emailData.RecEmailSubject;
                //deciding for the attachment
                if (emailData.RecEmailAttached != null && emailData.RecEmailAttached.Length != 0)
                {
                    foreach (string attachment in emailData.RecEmailAttached)
                    {
                        if (File.Exists(attachment.Trim()))
                        {
                            message.Attachments.Add(new Attachment(attachment.Trim()));
                        }
                    }
                }
                //add the body of the email
                if (!string.IsNullOrEmpty(emailData.RecEmailContent))
                {
                    message.Body = emailData.RecEmailContent;
                }
                message.IsBodyHtml = emailData.IsHtmsContent;
            }
            catch (ArgumentException ex)
            {
                if (!string.IsNullOrEmpty(ex.Message))
                {
                    return ex.Message.ToString();
                }
            }

/*// OPTIONAL PART :
            message.BodyEncoding = System.Text.Encoding.ASCII;  // System.Text.Encoding.UTF8;
            message.Priority = MailPriority.High;    // MailPriority.Normal;
            message.SubjectEncoding = System.Text.Encoding.UTF8;
            message.DeliveryNotificationOptions = DeliveryNotificationOptions.OnFailure | DeliveryNotificationOptions.OnSuccess;
*/// END OPTIONAL PART

            //SMTP client
            SmtpClient client = new SmtpClient(emailData.SmtpServer); // working smtp account
            //SmtpClient client = new SmtpClient();
            client.Host = emailData.SmtpServer;
            client.Port = emailData.PortNumber; // usually 25 or 587 or 465

            //credentials to login in to Gmail account
            client.UseDefaultCredentials = false;   // IMPORTANT NOTE: this statement has to be declared BEFORE
            // Credentials definition BUT NOT AFTER. Otherwise, Credentials
            // value will be set to null that will cause exception !!!

            client.Credentials = new NetworkCredential(emailData.SenderName, emailData.SenderPassword);
            client.DeliveryMethod = SmtpDeliveryMethod.Network;
            //enabled SSL
            client.EnableSsl = emailData.SSL;
            //set timeout:
            client.Timeout = (emailData.SenderTimeout != 0) ? 
                            emailData.SenderTimeout * TO_MILSEC : (int)SmtpTimeout.Recommd;

            if (!CheckConditionSSL(emailData.SSL, emailData.SenderName, emailData.SenderPassword))
            {
                status = "Sender Name and Password are required!";
            }
            try
            {
                //Send an email
                if (string.IsNullOrEmpty(status))
                {
                    client.Send(message);
                }
            }
            catch (SmtpFailedRecipientsException ex)
            {
                if (!string.IsNullOrEmpty(ex.Message))
                {
                    status = FAILURE + ex.Message;
                    if (!string.IsNullOrEmpty(ex.InnerException.Message))
                        status += '\n' + ex.InnerException.Message;
                }
            }
            catch (SmtpException ex)
            {
                if (!string.IsNullOrEmpty(ex.Message))
                {
                    status = FAILURE + ex.Message;
                    if (ex.InnerException != null && !string.IsNullOrEmpty(ex.InnerException.Message))  // condition extended on 20/12/2022
                        status += '\n' + ex.InnerException.Message;
                }
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(ex.Message))
                {
                    status = FAILURE + ex.Message.ToString();
                }
            }
            finally
            {
                if (string.IsNullOrEmpty(status))
                {
                    status = SUCCESS;
                }
                else
                { 
                   int pos = -1;
                    if ((pos = status.IndexOf(" Learn")) != -1)
                    {
                        status = status.Remove(pos);
                    } 
                }
                message.Dispose();
                client.Dispose();
                message = null;
                client = null;
            } //end of catch

            return status;
        }

        private bool CheckConditionSSL(bool ssl, string senderName, string password)
        {
            if (ssl && (string.IsNullOrEmpty(senderName) || string.IsNullOrEmpty(password)))
                return false;

            return true;
        }

        // added on 08/12/2014 : //////////////////////////////////////////////////////////////////
        public bool CleanupOldAttachments()
        {
            bool status = true;
            string error = null;
            string applicationPath = GetApplicationPhysicalPath() ?? Directory.GetCurrentDirectory();

            try
            {
                DirectoryInfo dirInfo = new DirectoryInfo(applicationPath);
                if (dirInfo != null)
                {
                    FileInfo[] fileInfos = dirInfo.GetFiles(FILE_TEMPLATE + FILE_EXTENSION, SearchOption.TopDirectoryOnly).Where(file => (file.LastWriteTime <= DateTime.Now.AddDays(-2) && file.Extension.ToLower().EndsWith(FILE_EXTENSION))).ToArray<FileInfo>();
                    if (fileInfos != null && fileInfos.Length != 0)
                    {
                    //  Program.ShowMessageBox("Started to delete files of A*.pdf type");   // TEST ONLY
                        foreach (FileInfo fileInfo in fileInfos)
                        {
                        //  Program.ShowMessageBox(string.Format("Deleting the file {0} ...", fileInfo.Name));  // TEST ONLY
                            fileInfo.Delete();
                            //if (!File.Exists(fileInfo.FullName))
                            //{
                            //    Program.ShowMessageBox(string.Format("File {0} was successfully deleted", fileInfo.Name));  // TEST ONLY
                            //}
                        }
                    //  Program.ShowMessageBox("Finished to delete files of A*.pdf type");  // TEST ONLY
                    }
                }
            }
            catch (DirectoryNotFoundException ex)
            {
                error = ex.Message;
            }
            catch (FileNotFoundException ex)
            {
                error = ex.Message;
            }
            catch (IOException ex)
            {
                error = ex.Message;
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
            finally
            {
                if (!string.IsNullOrEmpty(error))
                {
                    status = false;
                    Program.ShowMessageBox(error);
                }
            }

            return status;
        }

        private string GetApplicationPhysicalPath()
        {
            string appCurDomainDir = AppDomain.CurrentDomain.BaseDirectory;
            string appExecAssyPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string appCallAssyPath = Path.GetDirectoryName(Assembly.GetCallingAssembly().CodeBase.Substring(8));

            return (string.IsNullOrEmpty(appCurDomainDir) ? (string.IsNullOrEmpty(appExecAssyPath) ? (appCallAssyPath) : (appExecAssyPath)) : appCurDomainDir).TrimEnd(BACKSLASH);
        }
        // end added //////////////////////////////////////////////////////////////////////////////
    }
}
