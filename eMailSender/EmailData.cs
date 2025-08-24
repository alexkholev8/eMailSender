using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace eMailSender
{
    class EmailData
    {
        public const char DELIMITER = ';';

#region fields
        //private bool isHtmlContent;
        //private bool ssl;
        //private int portNumber;
        //private string smtpServer;
        //private string senderEmail;
        //private string senderName;
        //private string senderPassword;
        //private string recEmailSubject;
        //private string recEmailContent;
        //private string [] recEmailAddress;
        //private string [] recEmailAttached;
#endregion fields

#region accessors
        public bool IsHtmsContent
        {
            get;
            set;
        }

        public bool SSL
        {
            get;
            set;
        }

        public int PortNumber
        {
            get;
            set;
        }

        public string SmtpServer
        {
            get;
            set;
        }

        public string SenderEmail
        {
            get;
            set;
        }

        public string SenderName
        {
            get;
            set;
        }

        public string SenderPassword
        {
            get;
            set;
        }

        public int SenderTimeout
        {
            get;
            set;
        }

        public string RecEmailSubject
        {
            get;
            set;
        }

        public string RecEmailContent
        {
            get;
            set;
        }

        public string[] RecEmailAddress
        {
            get;
            set;
        }

        public string[] RecEmailAttached
        {
            get;
            set;
        }
#endregion accessors

#region constructors
        public EmailData()
        {
            // SSL = true; // added on 24/10/2013
        }

        public EmailData(bool isHtmlContent, bool ssl, int portNumber, int senderTimeout, string smtpServer,
            string senderEmail, string senderName, string senderPassword, string recEmailSubject, 
            string recEmailContent, string recEmailAddress, string recEmailAttached)
        { 
            IsHtmsContent       = isHtmlContent;
            PortNumber          = portNumber;
            SmtpServer          = smtpServer;
            SenderEmail         = senderEmail;
            SenderName          = senderName;
            SenderPassword      = senderPassword;
            SenderTimeout       = senderTimeout;
            RecEmailSubject     = recEmailSubject;
            RecEmailContent     = recEmailContent;
            RecEmailAddress     = recEmailAddress.Split(DELIMITER);
            RecEmailAttached    = recEmailAttached.Split(DELIMITER);
            SSL                 = ssl;
        }
#endregion constructors

#region methods
        public static EmailData GetEmailData(bool isHtmlContent, bool ssl, int portNumber, int senderTimeout, 
            string smtpServer, string senderEmail, string senderName, string senderPassword, 
            string recEmailSubject, string recEmailContent, string recEmailAddress, string recEmailAttached)
        {
            return new EmailData()
            {
                IsHtmsContent = isHtmlContent,
                PortNumber          = portNumber,
                SmtpServer          = smtpServer,
                SenderEmail         = senderEmail,
                SenderName          = senderName,
                SenderPassword      = senderPassword,
                SenderTimeout       = senderTimeout,
                RecEmailSubject     = recEmailSubject,
                RecEmailContent     = recEmailContent,
                RecEmailAddress     = recEmailAddress.Split(DELIMITER),
                RecEmailAttached    = recEmailAttached.Split(DELIMITER),
                SSL                 = ssl
            };
        }
#endregion methods

    }
}
