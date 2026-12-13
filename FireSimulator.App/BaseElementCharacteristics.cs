using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace FireSimulator.App
{
	public class BaseElementCharacteristics
	{
		public string ElementName;
		public Brush NormalFill;
		public Brush? NormalStroke;
		public bool IsOutside;
		public bool CanBurn;
		public double IgnitionTemperature;
		public double AmbientTemperature;
		public double BurningTemperature;

		public BaseElementCharacteristics(string elementName, Brush normalFill, Brush? normalStroke, bool isOutside, bool canBurn, double ignitionTemperature, double ambientTemperature, double burningTemperature)
		{
			ElementName = elementName;
			NormalFill = normalFill;
			NormalStroke = normalStroke;
			IsOutside = isOutside;
			CanBurn = canBurn;
			IgnitionTemperature = ignitionTemperature;
			AmbientTemperature = ambientTemperature;
			BurningTemperature = burningTemperature;
		}
	}
}