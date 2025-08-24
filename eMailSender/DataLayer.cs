using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using System.Data.Odbc;
using System.IO;

namespace eMailSender
{
    class DataLayer
    {
        private const string DEFAULT_CONNECTION_STRING  = @"DSN=Medical;Automatic_Timestamp=ON;SuppressWarnings=YES";
        private const string ALTTEST_CONNECTION_STRING  = @"DSN=rrdb;Automatic_Timestamp=ON;SuppressWarnings=YES";
        private const string KSAFIM_CONNECTION_STRING   = @"DSN={0};SuppressWarnings=YES,ConnectOption=SQL_DRIVER_CONNECT,SQL_DRIVER_NOPROMPT"; // added on 16/01/2022
        private const string INI_FILE_NAME  = "Medical.ini";
        private const string SECTION_KEY    = "[Database]";
        private const string LINE_KEY       = "DbParm=ConnectString='";
        private const string SP_GET_EMAIL_DATA  = "Creator.sp_email_broker";
        private const string SP_UPDATE_IS_DONE  = "Creator.sp_email_broker_done";
        private const string PARAM_LINE_CODE    = "@line_code";
        private const string PARAM_SENT_RESULT  = "@sent_result";
        private const string VERSION_CHECK_QRY  = "select @@version from dummy";
        private const string AUTHENTICATION_QRY = "SET TEMPORARY OPTION CONNECTION_AUTHENTICATION='Company=RR Systems;Application=Medical;Signature=000fa55157edb8e14d818eb4fe3db41447146f1571g39f4655dbd367a13689ceda04c5a1af8771cdd54'";
        private const string AUTHENTICATION_ERR = "Failed during Authentication";
        private const string SPACE  = " ";
        private const string NONE   = "none"; // ADDED ON 24/10/2013
        // added pn 16/01/2022 : ////////////////////////////////////////////////////////
        private const string PARAM_SELECT_QUERY = @"SELECT creator.t_parameter.par_val 
FROM creator.t_parameter WHERE 
(creator.t_parameter.par_group = 'system' AND 
creator.t_parameter.par_owner = 'global' AND 
creator.t_parameter.par_name = :par_name)";
        // end added on 16/01/2022 //////////////////////////////////////////////////////
        private static readonly char[] BAD_CHARSET = { '\r','\n','\t' };
        private const int LAST_VERSION = 11;
        private const char POINT = '.';
        private const char BLANK = ' ';
        // added on 16/01/2022 : /////////////////////////////////////////
        private const string PAR_NAME = "par_name";
        internal protected static readonly string[] EmailFieldsArray = {
            "sender",
            "recept",
            "subject",
            "message",
            "smtp_server",
            "port",
            "user_name",
            "password",
            "ssl",
            "timeout",
            "attachment"
        };
        // end added on 16/01/2022 ///////////////////////////////////////

        private static OdbcConnection GetOpenedConnection(string connString)
        {
            if (string.IsNullOrEmpty(connString))
            {
                connString = GetConnectionString() ?? DEFAULT_CONNECTION_STRING;
            }

            OdbcConnection conn = null;
            try
            {
                conn = new OdbcConnection(connString);
                if (conn != null)
                {
                    conn.Open();
                }
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(ex.Message))
                {
                    if (Program.consol)
                        Console.WriteLine(ex.Message);
                    if (Program.msgBox)
                        Program.ShowMessageBox(ex.Message);
                    conn = null;
                }
                CloseConnection(conn);
            }

            return conn;
        }

        private static void CloseConnection(OdbcConnection conn)
        {
            if (conn != null)
            {
                if (conn.State == ConnectionState.Open)
                {
                    conn.Close();
                }
                conn.Dispose();
                conn = null;
            }
        }

        public static string GetConnectionString()
        { 
            string ret = null;
            string err = null;
            if (!File.Exists(INI_FILE_NAME))
                return ret;
            using (StreamReader reader = new StreamReader(INI_FILE_NAME))
            {
                try
                {
                    reader.DiscardBufferedData();
                    string line;
                    bool match = false;
                    // Read and display lines from the file until the end of the file is reached. 
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Contains(SECTION_KEY))
                        {
                            match = true;
                            ret = string.Empty;
                            continue;
                        }
                        if (match)
                        {
                            if (line.Contains(LINE_KEY))
                            {
                                ret += line;
                            }
                            if (line.Contains('['))
                            {
                                break;
                            }
                        }
                    }
                }
                catch (IOException ex)
                {
                    err = ex.Message.ToString();
                }
                catch (Exception ex)
                {
                    err = ex.Message.ToString();
                }
                finally
                {
                    if (!string.IsNullOrEmpty(err))
                    {
                        if (Program.consol)
                            Console.WriteLine(err);
                        if (Program.msgBox)
                            Program.ShowMessageBox(err);
                        ret = null;
                    }
                }
            }

            if (!string.IsNullOrEmpty(ret))
                ret = ret.Substring(LINE_KEY.Length).Split(',')[0].Trim('\'');
            //ret = ALTTEST_CONNECTION_STRING;    // TEST ONLY

            return ret;
        }

        // overloaded function added on 16/01/2022 : /////////////////////
        public static string GetConnectionString(string DSN)
        {
            string connStr = string.Format(KSAFIM_CONNECTION_STRING, DSN);

            return connStr;
        }
        // end overloaded function added on 16/01/2022 ///////////////////

        public static EmailData GetEmailDataFromDb(string connString, int lineCode)
        {
            EmailData emailData = null;
            OdbcConnection conn = GetOpenedConnection(connString);
             if (conn == null)
                return emailData;
            Authentication(conn);   // added on 17/10/2013

            OdbcCommand cmd = new OdbcCommand();
            if (cmd == null)
            {
                CloseConnection(conn);
                return emailData;
            }
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Connection = conn;
            cmd.CommandText = string.Format("call {0} (?)", SP_GET_EMAIL_DATA);
            cmd.Parameters.AddWithValue(PARAM_LINE_CODE, lineCode);
            string sError = string.Empty;

            DataTable dtData = new DataTable();
            try
            {
                using (OdbcDataAdapter dataAdapter = new OdbcDataAdapter(cmd))
                {
                    dataAdapter.Fill(dtData);
                }
                if (dtData != null && dtData.Rows.Count == 1)
                {
                    emailData = new EmailData()
                    {
                        IsHtmsContent = dtData.Rows[0]["html_content"].ToString().ToUpper() == "Y" ? true : false,
                        PortNumber = Convert.ToInt32(dtData.Rows[0]["port_num"].ToString()),
                        SmtpServer = dtData.Rows[0]["smtp_name"].ToString(),
                        SenderEmail = dtData.Rows[0]["sender_email"].ToString(),
                        SenderName = dtData.Rows[0]["sender_name"].ToString(),
                        SenderPassword = dtData.Rows[0]["sender_password"].ToString(),
                        SenderTimeout = Convert.ToInt32(dtData.Rows[0]["sender_timeout"].ToString()),
                        RecEmailSubject = GetEmailSubject(dtData.Rows[0]["rec_email_subject"].ToString()),
                        RecEmailContent = dtData.Rows[0]["rec_email_content"].ToString(),
                        RecEmailAddress = dtData.Rows[0]["rec_email_address"].ToString().Split(EmailData.DELIMITER),
                        RecEmailAttached = dtData.Rows[0]["rec_email_attached"].ToString().Split(EmailData.DELIMITER),
                        // added on 27/10/2013 : //////////////////////////////////////////////////
                        SSL = GetValueSSL(dtData.Rows[0]["applyssl"])
                        //(string.IsNullOrEmpty(dtData.Rows[0]["applyssl"].ToString())) ?
                        //    false : ((dtData.Rows[0]["applyssl"].ToString().ToUpper() == "Y") ? true : false)
                        // end added //////////////////////////////////////////////////////////////
                    };
                }
            }
            catch (OdbcException ex)
            {
                sError = ex.Message.ToString();
            }
            catch (Exception ex)
            {
                sError = ex.Message.ToString();
            }
            finally
            {
                if (!string.IsNullOrEmpty(sError))
                {
                    emailData = null;
                    if (Program.consol)
                        Console.WriteLine(sError);
                    if (Program.msgBox)
                        Program.ShowMessageBox(sError);
                }
                dtData.Dispose();
                cmd.Dispose();
                CloseConnection(conn);
            }

            return emailData;
        }

        // overloaded function added on 16/01/2022 : /////////////////////
        public static EmailData GetEmailDataFromDb(string connString, string emailTo)
        {
            EmailData emailData = new EmailData();
            string sError = string.Empty;

            try
            {
                using (OdbcConnection conn = GetOpenedConnection(connString))
                {
                    if (conn != null)
                    {
                        Authentication(conn);
                        using (OdbcCommand cmd = new OdbcCommand())
                        {
                            if (cmd != null)
                            {
                                cmd.CommandType = CommandType.Text;
                                cmd.Connection  = conn;
                                cmd.CommandText = PARAM_SELECT_QUERY.Replace("\r\n", "");

                                foreach (string field in EmailFieldsArray)
                                {
                                    if (cmd.Parameters.Count > 0)
                                        cmd.Parameters.Clear();

                                    cmd.Parameters.AddWithValue(PAR_NAME, field as object);
                                    string value = cmd.ExecuteScalar().ToString();

                                    switch (field)
                                    {
                                        case "sender":
                                            emailData.SenderEmail = value;
                                            break;
                                        case "recept":
                                            // case corrected on 15/02/2022
                                            emailData.RecEmailAddress = string.IsNullOrEmpty(emailTo) ?
                                                value.Split(EmailData.DELIMITER) :
                                                emailTo.Split(EmailData.DELIMITER);
                                            break;
                                        case "subject":
                                            emailData.RecEmailSubject = GetEmailSubject(value);
                                            break;
                                        case "message":
                                            emailData.RecEmailContent = value;
                                            break;
                                        case "smtp_server":
                                            emailData.SmtpServer = value;
                                            break;
                                        case "port":
                                            emailData.PortNumber = int.Parse(value);
                                            break;
                                        case "user_name":
                                            emailData.SenderName = value;
                                            break;
                                        case "password":
                                            emailData.SenderPassword = value;
                                            break;
                                        case "ssl":
                                            emailData.SSL = GetValueSSL(value);
                                            break;
                                        case "timeout":
                                            emailData.SenderTimeout = int.Parse(value);
                                            break;
                                        case "attachment":
                                            emailData.RecEmailAttached = value.Split(EmailData.DELIMITER);
                                            break;
                                    }
                                }
                                
                            }
                        }
                    }               

                    CloseConnection(conn);
                }
            }
            catch (OdbcException ex)
            {
                sError = ex.Message.ToString();
            }
            catch (Exception ex)
            {
                sError = ex.Message.ToString();
            }
            finally
            {
                if (!string.IsNullOrEmpty(sError))
                {
                    emailData = null;
                    if (Program.consol)
                        Console.WriteLine(sError);
                    if (Program.msgBox)
                        Program.ShowMessageBox(sError);
                }
            }

            return emailData;
        }
        //string[] fields = DataLayer.EmailFieldsSet
        // end overloaded function added on 16/01/2022 ///////////////////

        public static string SetEmailStatus(string connString, int lineCode, string emailStatus)
        {
            string error = string.Empty;
            OdbcConnection conn = GetOpenedConnection(connString);
            if (conn == null)
                return error;

            OdbcCommand cmd = new OdbcCommand();
            if (cmd == null)
            {
                CloseConnection(conn);
                return error;
            }
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Connection = conn;
            cmd.CommandText = string.Format("call {0} (?, ?)", SP_UPDATE_IS_DONE);
            cmd.Parameters.AddWithValue(PARAM_LINE_CODE, lineCode);
            cmd.Parameters.AddWithValue(PARAM_SENT_RESULT, emailStatus);

            try
            {
                int ret = cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(ex.Message))
                {
                    error = ex.Message.ToString();
                    if (Program.consol)
                        Console.WriteLine(error);
                    if (Program.msgBox)
                        Program.ShowMessageBox(error);
                }
            }
            finally
            {
                CloseConnection(conn);
                cmd.Dispose();
            }

            return error;
        }

        private static string CheckVersion(OdbcConnection conn)
        { 
            string version = null;
            OdbcCommand command = new OdbcCommand(VERSION_CHECK_QRY, conn);
            if (command == null)
                return version;

            try
            {
                version = command.ExecuteScalar().ToString();
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(ex.Message))
                {
                    if (Program.consol)
                        Console.WriteLine(ex.Message);
                    if (Program.msgBox)
                        Program.ShowMessageBox(ex.Message);
                }
            }
            finally
            {
                command.Dispose();
            }

            return version;
        }

        private static void Authentication(OdbcConnection conn)
        { 
            try
            {
                string version = CheckVersion(conn);
                if (string.IsNullOrEmpty(version))
                    return;
                if (Convert.ToInt32(version.Replace(POINT, BLANK).Substring(0, 2)) >= LAST_VERSION)
                {
                    OdbcCommand cmd = new OdbcCommand(AUTHENTICATION_QRY, conn);
                    int ret = cmd.ExecuteNonQuery();
                    cmd.Dispose();
                }
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(ex.Message))
                {
                    if (Program.consol)
                        Console.WriteLine(ex.Message);
                    if (Program.msgBox)
                        Program.ShowMessageBox(ex.Message);
                }
                throw new Exception(AUTHENTICATION_ERR);
            }
        }

        private static string GetEmailSubject(string subject)
        {
            string [] subjects = subject.Split(BAD_CHARSET, StringSplitOptions.RemoveEmptyEntries);

            return string.Join(SPACE, subjects);
        }

        private static bool GetValueSSL(object obj)
        {
            if (obj == DBNull.Value)
            {
                return false;
            }
            string ssl = obj.ToString();
            if (string.IsNullOrEmpty(ssl))
            {
                return false;
            }

            return (ssl.ToUpper() == "Y" || ssl == "1") ? true : false; // condition extended on 16/01/2022
        }
    }
}
