// Arrow baseline, isolated behind production host adapters. See migration documentation.
namespace TidyCommercial {
using System;
using System.Collections.Generic;

namespace XrCode
{
    public class WHRecord
    {
        public int id;
        public int level;
        public string createDate;
        public float money;
        public bool ifFinish;

        public string GetStatuText()
        {
            return FacadeLanguage.GetText(ifFinish ? "10232" : "10231");  
        }

        public string GetCreateDateText()
        {
            return createDate.Replace("|", "/");
        }

        public void SetInfo(int id, int level, float money)
        {
            this.id = id;
            this.level = level;
            createDate = DateTime.Now.ToString("dd|MM|yyyy");
            this.money = money;
            ifFinish = false;

            
        }

        public string GetInfoByString()
        {
            return $"{id}-{level}-{createDate}-{money}-{ifFinish}";
        }

        public void SetInfoByString(string data)
        {
            string[] datas = data.Split("-");
            id = int.Parse(datas[0]);
            level = int.Parse(datas[1]);
            createDate = datas[2];
            money = float.Parse(datas[3]);
            ifFinish = bool.Parse(datas[4]);
        }
    }
}

}
