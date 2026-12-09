using System;
using System.Collections.Generic;
using System.IO;

namespace sserr.Setup
{
    public class GuidCreator
    {
        public static void CreateGuids()
        {
            var guidList = new List<string>();
            for (int i = 0; i < 100; ++i)
            {
                guidList.Add(sserr.Common.DataContext.getGuidForMySql(Guid.NewGuid()));
            }

            File.WriteAllLines("guids.txt", guidList);
        }
    }
}
