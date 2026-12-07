using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class Carpet : OpenFloor
    {
        public Carpet() : base (0.6, 150, 14)
        {

        }
        public override int MonetaryCost
        {
            get { return 60; }
        }
    }
}
