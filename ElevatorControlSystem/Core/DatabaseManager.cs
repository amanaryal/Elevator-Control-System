using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;

namespace ElevatorControlSystem.Core
{
    public class DatabaseManager
    {
        private string connectionString;
        private SqlDataAdapter dataAdapter;
        private DataSet dataSet;
        private SqlCommandBuilder commandBuilder;

        public DatabaseManager()
        {
            // Use relative path for portability
            string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
            Directory.CreateDirectory(dbPath);

            // Connection string - UPDATE THIS with your SQL Server details
            connectionString = @"Server=localhost;Database=ElevatorDB;Integrated Security=true;";

            dataSet = new DataSet();
            InitializeAdapter();
        }

        private void InitializeAdapter()
        {
            try
            {
                string query = "SELECT * FROM OperationLog";
                dataAdapter = new SqlDataAdapter(query, connectionString);
                commandBuilder = new SqlCommandBuilder(dataAdapter);

                dataAdapter.Fill(dataSet, "OperationLog");
            }
            catch (Exception ex)
            {
                throw new Exception("Database initialization failed: " + ex.Message);
            }
        }

        public void AddLog(string action)
        {
            try
            {
                DataRow newRow = dataSet.Tables["OperationLog"].NewRow();
                newRow["LogDate"] = DateTime.Now.Date;
                newRow["LogTime"] = DateTime.Now.TimeOfDay;
                newRow["Action"] = action;

                dataSet.Tables["OperationLog"].Rows.Add(newRow);
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to add log: " + ex.Message);
            }
        }

        public void SaveChanges()
        {
            try
            {
                // Use disconnected model - Update via DataAdapter
                dataAdapter.Update(dataSet, "OperationLog");
                dataSet.Tables["OperationLog"].AcceptChanges();
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to save changes: " + ex.Message);
            }
        }

        public DataTable GetAllLogs()
        {
            try
            {
                // Refresh data from database
                dataSet.Tables["OperationLog"].Clear();
                dataAdapter.Fill(dataSet, "OperationLog");
                return dataSet.Tables["OperationLog"];
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to retrieve logs: " + ex.Message);
            }
        }

        public void ClearAllLogs()
        {
            try
            {
                dataSet.Tables["OperationLog"].Clear();
                dataAdapter.Update(dataSet, "OperationLog");
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to clear logs: " + ex.Message);
            }
        }

        public void ExportLogs(string filePath)
        {
            try
            {
                DataTable dt = GetAllLogs();
                using (StreamWriter sw = new StreamWriter(filePath))
                {
                    // Write headers
                    sw.WriteLine("ID,Date,Time,Action");

                    // Write data
                    foreach (DataRow row in dt.Rows)
                    {
                        sw.WriteLine($"{row["ID"]},{row["LogDate"]},{row["LogTime"]},{row["Action"]}");
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to export logs: " + ex.Message);
            }
        }
    }
}

