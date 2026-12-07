using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class Kitchen : OpenFloor
    {
        public Kitchen(double flammability) : base(0.3)
        {
        }
        public override int MonetaryCost
        {
            get { return 10000; }
        }
    }
}
