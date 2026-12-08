using System;
using System.IO;

namespace BlogReader.Stores
{
    public abstract class BaseStore
    {
        public readonly string DataItemsFolderPath;

        public BaseStore()
        {
            DataItemsFolderPath = AppDomain.CurrentDomain.BaseDirectory + @"\DataItems";
            if (Directory.Exists(DataItemsFolderPath) == false)
            {
                Directory.CreateDirectory(DataItemsFolderPath);
            }
        }

        public virtual void Dispose() { }
    }
}
