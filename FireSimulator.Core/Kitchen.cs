using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class Kitchen : OpenFloor
    {
        public Kitchen(double flammability) : base(flammability)
        {
        }
        public override int MonetaryCost
        {
            get { return 10000; }
        }
    }
}
