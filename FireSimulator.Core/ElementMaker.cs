using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public static class ElementMaker
    {
        public static BuildingElement CreateElement(char symbol) 
        {
            switch (symbol) 
            {
                case '#':
                    return new Wall();
                case 'F':
                    return new FireDoor(10);
                case '.':
                    return new OpenFloor(0.4);
                case 'U': //for now furniture is just less flammable floors
                    return new OpenFloor(0.8, 140);
                case 'D': //for now doors are just less flammable floors
                    return new OpenFloor(0.6, 195);
                case 'E':
                    return new Exit();
                case 'S':
                    return new Stairwell();
                case 'K':
                    return new Kitchen(0.5);
                case 'T':
                    return new ElectricalObject();
                case '_':
                    return new Outside();
                default:
                    throw new ArgumentException($"Unknown symbol has been used: {symbol}");
            }
        }
    }
}
