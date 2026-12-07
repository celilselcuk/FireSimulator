using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class Door : OpenFloor
    {
        public Door() : base(0.6, 250)
        {
        }
        public override int MonetaryCost
        {
            get { return 350; }
        }
    }
}
