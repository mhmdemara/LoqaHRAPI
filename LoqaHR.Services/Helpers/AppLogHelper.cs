namespace LoqaHR.Services.Helpers
{
    public class AppLogHelper
    {
        public static void CreateLogStatic(string fileName, string resultMsg)
        {
            try
            {
                string strPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot" ,"LogFiles", fileName + ".txt");// @"D:\Rekha\Log.txt";
                if (!File.Exists(strPath))
                {
                    File.Create(strPath).Dispose();
                }
                using (StreamWriter sw = File.AppendText(strPath))
                {
                    sw.WriteLine("===========Start============= " + DateTime.Now);
                    sw.WriteLine("Error Message: " + resultMsg);
                    sw.WriteLine("===========End============= " + DateTime.Now);
                }
                //logger.LogError($"Error {ex.Message} - {ex.InnerException?.Message}");
            }
            catch
            {
            }
        }
    }
}
