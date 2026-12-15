using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using FireSimulator.Core;
using System.Windows.Threading;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Media.Media3D;




namespace FireSimulator.App
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {

        private Random RandomFire = new Random();
        private Building building;
        private int currentFloorNumber = 0;
        private bool singleFloorView = false;
        private int personFloorNumber = -1;
        private int personX = -1;
        private int personY = -1;
        private List<(int floorNumber, int x, int y)> currentPath = new();
        private int cellSize = 12;
        private int floorGap = 3;
        private SolidColorBrush gridColour = new SolidColorBrush(Color.FromRgb(200, 200, 200));
        private SolidColorBrush[] heatTint = new SolidColorBrush[20];
        private SolidColorBrush[] charcoalTint = new SolidColorBrush[20];
        private List<Rectangle[,]> floorRectangles = new List<Rectangle[,]>();
        private List<BaseElementCharacteristics[,]> floorAppearances = new List<BaseElementCharacteristics[,]>();
        private DispatcherTimer timer;
        private SimulationRepository repo;
        private int currentRunId = -1;
        private int currentLayoutId = -1;
        private bool programUpdatingPlaybackSlider = false;
        private int playbackStepNum = -1; //-1 meaning live view, otherwise that step frame is being viewed
        private bool evacuationPathRequested = false;
        private string pathToBuildings = "";
        private bool runningSim = false;
        private TextBlock[] OverviewOfFloor;

        private void CreateHeatBrushes()
        {
            Color cool = Color.FromRgb(235, 216, 184);
            Color hot = Color.FromRgb(215, 65, 20);

            for (int i = 0; i < heatTint.Length; i++)
            {
                double fraction = (double)i / (heatTint.Length - 1);

                byte red = (byte)(cool.R + (hot.R - cool.R) * fraction);
                byte green = (byte)(cool.G + (hot.G - cool.G) * fraction);
                byte blue = (byte)(cool.B + (hot.B - cool.B) * fraction);

                SolidColorBrush brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
                brush.Freeze();
                heatTint[i] = brush;
            }
        }

        private void CreateCharcoalBrushes()
        {
            Color cool = Color.FromRgb(25, 25, 25);
            Color hot = Color.FromRgb(140, 44, 21);

            for (int i =0; i < charcoalTint.Length; i++)
            {
                double fraction = (double)i / (charcoalTint.Length - 1);

                byte red = (byte)(cool.R + (hot.R - cool.R) * fraction);
                byte green = (byte)(cool.G + (hot.G - cool.G) * fraction);
                byte blue = (byte)(cool.B + (hot.B - cool.B) * fraction);

                SolidColorBrush brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
                brush.Freeze();
                charcoalTint[i] = brush;
            }
        }

        public MainWindow()
        {
            InitializeComponent();
            string databasePath = System.IO.Path.Combine(AppContext.BaseDirectory, "simulation.db");
            repo = new SimulationRepository(databasePath);
            CreateHeatBrushes();
            CreateCharcoalBrushes();

            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(StepDelaySlider.Value);
            timer.Tick += TimeTicker;

            FireTypeSelector.DisplayMemberPath = nameof(FireType.Name);
            FireTypeSelector.Items.Add(new SolidCombustibleFire());
            FireTypeSelector.Items.Add(new FlammableLiquidFire());
            FireTypeSelector.Items.Add(new CookingOilFire());
            FireTypeSelector.SelectionChanged += ChangeFireType;

            string floorPlansFolder = System.IO.Path.Combine(AppContext.BaseDirectory, "FloorPlans");
            if (Directory.Exists(floorPlansFolder))
            {
                BuildingSelector.DisplayMemberPath = nameof(DirectoryInfo.Name);

                foreach (string folder in Directory.GetDirectories(floorPlansFolder))
                {
                    BuildingSelector.Items.Add(new DirectoryInfo(folder));
                }
            }
            if (BuildingSelector.Items.Count == 0)
            {
                MessageBox.Show("No building folders were found in the FloorPlans folder");
                return;
            }

            BuildingSelector.SelectionChanged += ChangeBuilding;
            BuildingSelector.SelectedIndex = 0;
        }

        private void ChangeBuilding(object sender, SelectionChangedEventArgs e)
        {
            if (BuildingSelector.SelectedItem is DirectoryInfo selectedFolder)
            {
                LoadSelectedBuilding(selectedFolder.FullName);
            }
        }

        private void ChangeFireType(object sender, SelectionChangedEventArgs e)
        {
            if (FireTypeSelector.SelectedItem is FireType selectedFireType)
            {
                building.currentFireType = selectedFireType;
            }
        }
        private void CreateFloorOverview()
        {
            OverviewOfFloor = new TextBlock[building.FloorCount];

            for (int floorNumber = building.FloorCount - 1; floorNumber >= 0; floorNumber--)
            {
                TextBlock line = new TextBlock();
                OverviewPanel.Children.Add(line);
                OverviewOfFloor[floorNumber] = line;
            }
        }

        private void UpdateFloorOverview(OwnHashtable<(int floorNumber, int x, int y), (CellState state, double temperature)>? recordedFrame = null)
        {
            int totalDamageCost = 0;
            
            for (int floorNumber = building.FloorCount - 1; floorNumber >= 0; floorNumber--)
            {
                Floor floor = building.GetFloor(floorNumber);
                int burningCellCount = 0;
                double? maxUnburnedTemp = null;

                for (int y = 0; y < floor.Height; y++)
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Cell cell = floor.GetCell(x, y);
                        CellState state;
                        double temperature;

                        if (recordedFrame is null)
                        {
                            state = cell.State;
                            temperature = cell.Temperature;
                        }
                        else
                        {
                            var recordedCell = recordedFrame[(floorNumber, x, y)];
                            state = recordedCell.state;
                            temperature = recordedCell.temperature;
                        }

                        if (state == CellState.BurnedOut)
                        {
                            totalDamageCost += cell.Element.MonetaryCost;
                        }
                        if (state == CellState.Burning)
                        {
                            burningCellCount++;
                        }
                        else if (state == CellState.Unburned && cell.Element is not Outside)
                        {
                            if (!maxUnburnedTemp.HasValue || temperature > maxUnburnedTemp.Value)
                            {
                                maxUnburnedTemp = temperature;
                            }
                        }
                    }
                }
                string tempText = "No unburned cells";
                if (maxUnburnedTemp.HasValue)
                {
                    tempText = $"{maxUnburnedTemp.Value:F0}°C";
                }

                string flashoverText = "Not reached";
                if (floor.FlashoverStep.HasValue)
                {
                    int step = floor.FlashoverStep.Value;
                    if (recordedFrame is null || step <= playbackStepNum)
                    {
                        double minutes = step * ((double)building.SecondsPerStep / 60.0);
                        flashoverText = $"Step {step} ({minutes:0.#} min)";
                    }
                    
                }
                OverviewOfFloor[floorNumber].Text = $"Floor {floorNumber} has {burningCellCount} burning cells\n Max unburned: {tempText}\n Flashover indicator: {flashoverText}";
            }
            DamageCostText.Text = $"Interior Damage Cost: £{totalDamageCost:N0}";
        }

        private void UpdatePlaybackSlider()
        {
            programUpdatingPlaybackSlider = true;

            try
            {
                PlaybackSlider.Maximum = building.StepNumber;
                if (timer.IsEnabled)
                {
                    PlaybackSlider.Value = building.StepNumber;
                }
            }
            finally
            {
                programUpdatingPlaybackSlider = false;
            }
        }

        private void TimeTicker(object? sender, EventArgs e)
        {
            building.Step();
            repo.SaveFrame(currentRunId, building.StepNumber, building);
            UpdatePlaybackSlider();
            RefreshGrid();
        }

        private void LoadSelectedBuilding(string folderPath)
        {
            timer.Stop();
            currentRunId = -1;
            playbackStepNum = -1;
            PlaybackSlider.Maximum = 0;
            PlaybackSlider.Value = 0;
            building = FloorPlanLoader.LoadBuilding(folderPath, 1);
            pathToBuildings = folderPath;

            List<string> floorLayouts = new List<string>();

            for (int floorNum = 0; floorNum < building.FloorCount; floorNum++)
            {
                string floorPath = System.IO.Path.Combine(folderPath, $"Floor{floorNum}.txt");
                string floorText = File.ReadAllText(floorPath);
                floorLayouts.Add(floorText);
            }

            string floorSeparator = Environment.NewLine + "------FLOOR------" + Environment.NewLine;
            string layoutText = string.Join(floorSeparator, floorLayouts);
            string buildingName = new DirectoryInfo(folderPath).Name;

            currentLayoutId = repo.SaveLayout(buildingName, building.GetFloor(0).Width, building.GetFloor(0).Height, layoutText);

            currentFloorNumber = 0;
            singleFloorView = false;
            runningSim = false;
            personFloorNumber = -1;
            personX = -1;
            personY = -1;
            currentPath.Clear();
            evacuationPathRequested = false;

            ManualIgnition.IsEnabled = true;
            AutomaticKitchenIgnition.IsEnabled = true;
            AutomaticElectricalIgnition.IsEnabled = true;
            ManualIgnition.IsChecked = true;
            FireTypeSelector.IsEnabled = true;
            FireTypeSelector.SelectedIndex = 0;

            CreateGrid();
            OverviewPanel.Children.Clear();
            CreateFloorOverview();
            FloorButtonsPanel.Children.Clear();

            for (int floorNumber = building.FloorCount - 1; floorNumber >= 0; floorNumber--)
            {
                Button switchFloorButton = new Button();
                switchFloorButton.Content = $"Floor {floorNumber}";
                switchFloorButton.Tag = floorNumber;
                switchFloorButton.Click += ClickSwitchFloorButton;
                FloorButtonsPanel.Children.Add(switchFloorButton);
            }

            RefreshFloorView(false);
            CaptureAppearancesOfTiles();
        }

        private void ClickSwitchFloorButton(object sender, RoutedEventArgs e)
        {
            Button clicked = (Button)sender;
            currentFloorNumber = (int)clicked.Tag;
            RefreshFloorView(true);
        }

        private int GetFloorTop(int floorNumber)
        {
            int top = 0;
            for (int i = building.FloorCount - 1; i > floorNumber; i--)
            {
                Floor floorAbove = building.GetFloor(i);
                top += (floorAbove.Height + floorGap) * cellSize;
            }
            return top;
        }

        private void CaptureAppearancesOfTiles()
        {
            floorAppearances.Clear();
            for (int floorNumber = 0; floorNumber < building.FloorCount; floorNumber++)
            {
                Floor floor = building.GetFloor(floorNumber);
                Rectangle[,] rectangles = floorRectangles[floorNumber];

                BaseElementCharacteristics[,] appearances = new BaseElementCharacteristics[floor.Width, floor.Height];

                for (int y = 0; y < floor.Height; y++)
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Cell cell = floor.GetCell(x, y);
                        Rectangle cellRect = rectangles[x, y];

                        Brush normalFill = cellRect.Fill;

                        if (cell.Element is Outside)
                        {
                            normalFill = Brushes.Transparent;
                        }

                        appearances[x, y] = new BaseElementCharacteristics(cell.Element.GetType().Name, normalFill, cellRect.Stroke, cell.Element is Outside, cell.Element.Flammability > 0, cell.Element.IgnitionTemperature, cell.AmbientTemp, cell.BurningTemp);
                    }
                }

                floorAppearances.Add(appearances);
            }
        }

        private void CreateGrid()
        {
            FloorCanvas.Children.Clear();
            floorRectangles.Clear();

            int widestFloor = 0;

            for (int floorNumber = 0; floorNumber < building.FloorCount; floorNumber++)
            {
                Floor floor = building.GetFloor(floorNumber);
                int floorTop = GetFloorTop(floorNumber);
                Rectangle[,] rectangles = new Rectangle[floor.Width, floor.Height];

                floorRectangles.Add(rectangles);

                if (floor.Width > widestFloor)
                {
                    widestFloor = floor.Width;
                }

                for (int y = 0; y < floor.Height; y++)
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Rectangle cellRect = new Rectangle();
                        cellRect.Width = cellSize;
                        cellRect.Height = cellSize;

                        Canvas.SetLeft(cellRect, x * cellSize);
                        Canvas.SetTop(cellRect, floorTop + y * cellSize);

                        FloorCanvas.Children.Add(cellRect);
                        rectangles[x, y] = cellRect;
                    }
                }
            }
            Floor bottomFloor = building.GetFloor(0);
            FloorCanvas.Width = widestFloor * cellSize;
            FloorCanvas.Height = GetFloorTop(0) + bottomFloor.Height * cellSize;
        }

        private void RefreshFloorView(bool showSingleFloor)
        {
            singleFloorView = showSingleFloor;
            int canvasWidth = 0;
            int canvasHeight = 0;

            if (singleFloorView)
            {
                Title = $"Fire Simulator - {building.FloorCount} floors loaded - Viewing Floor {currentFloorNumber}";
            }
            else
            {
                Title = $"Fire Simulator - {building.FloorCount} floors loaded - Viewing all floors";
            }

            for (int floorNumber = 0; floorNumber < building.FloorCount; floorNumber++)
            {
                Rectangle[,] rectangles = floorRectangles[floorNumber];
                if (singleFloorView && floorNumber != currentFloorNumber)
                {
                    foreach(Rectangle cellRect in rectangles)
                    {
                        cellRect.Visibility = Visibility.Collapsed;
                    }
                    continue;
                }

                Floor floor = building.GetFloor(floorNumber);
                int top = 0;

                if (!singleFloorView)
                {
                    top = GetFloorTop(floorNumber);
                }

                for (int y = 0; y < floor.Height; y++)
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Canvas.SetTop(rectangles[x, y], top + y * cellSize);
                    }
                }
                canvasWidth = Math.Max(canvasWidth, floor.Width * cellSize);
                canvasHeight = Math.Max(canvasHeight, top + floor.Height * cellSize);
            }

            FloorCanvas.Width = canvasWidth;
            FloorCanvas.Height = canvasHeight;
            if (playbackStepNum >= 0)
            {
                ShowRecordedStep(playbackStepNum);
            }
            else
            {
                RefreshGrid();
            }
        }

        private void ShowRecordedStep(int stepNumber)
        {
            if (currentRunId == -1)
            {
                return;
            }

            var frame = repo.LoadFrame(currentRunId, stepNumber);

            if (frame.Count == 0 )
            {
                return;
            }

            playbackStepNum = stepNumber;

            Brush fireBrush = Brushes.Orange;

            if (building.currentFireType is FlammableLiquidFire)
            {
                fireBrush = Brushes.Red;

            }
            else if (building.currentFireType is CookingOilFire)
            {
                fireBrush = Brushes.Gold;
            }

            for (int floorNumber = 0; floorNumber < floorRectangles.Count; floorNumber++)
            {
                if (singleFloorView && floorNumber != currentFloorNumber) continue;
                RenderRecordedFloor(floorNumber, frame, fireBrush);
            }

            if (evacuationPathRequested)
            {
                currentPath = EvacuationPathFinder.PathFinding(
                    building, personFloorNumber, personX, personY, frame);

                foreach (var position in currentPath)
                {
                    Rectangle[,] routeFloor = floorRectangles[position.floorNumber];
                    routeFloor[position.x, position.y].Fill = Brushes.Cyan;
                }

                UpdateRouteInfo(frame);
                if(currentPath.Count == 0)
                {
                    RouteInfo.Text = "No route to exit the building was found";
                }
            }

            if (personFloorNumber >= 0 && personX >= 0 && personY >= 0)
            {
                Rectangle[,] personFloor = floorRectangles[personFloorNumber];
                personFloor[personX, personY].Fill = Brushes.Magenta;
            }

            UpdateFloorOverview(frame);
            double minutes = stepNumber * building.SecondsPerStep / 60.0;
            SimulationFrameNumberText.Text = $"Playback: Step {stepNumber} ({minutes:0.#} minutes)";
        }

        private void RenderRecordedFloor(int floorNumber, OwnHashtable<(int floorNumber, int x, int y), (CellState state, double temperature)> frame, Brush fireBrush)
        {
            Rectangle[,] rectangles = floorRectangles[floorNumber];
            BaseElementCharacteristics[,] appearances =  floorAppearances[floorNumber];

            for (int y = 0; y < rectangles.GetLength(1); y++)
            {
                for (int x = 0; x < rectangles.GetLength(0); x++)
                {
                    Rectangle cellRect = rectangles[x, y];
                    BaseElementCharacteristics appearance = appearances[x, y];
                    if (appearance.IsOutside)
                    {
                        cellRect.Visibility = Visibility.Hidden;
                        continue;

                    }
                    else
                    {
                        cellRect.Visibility = Visibility.Visible;
                    }

                    CellState state = frame[(floorNumber, x, y)].state;
                    double temperature = frame[(floorNumber, x, y)].temperature;

                    Brush desiredFill = appearance.NormalFill;
                    Brush? desiredStroke = null;

                    if (state == CellState.Burning)
                    {
                        desiredFill = fireBrush;
                    }
                    else if (state == CellState.BurnedOut)
                    {
                        double remainingHeat = temperature - appearance.AmbientTemperature;
                        double fullHeat = appearance.BurningTemperature - appearance.AmbientTemperature;
                        double fraction = Math.Clamp(remainingHeat / fullHeat, 0, 1);

                        int index = (int)(fraction * (charcoalTint.Length - 1));
                        desiredFill = charcoalTint[index];
                    }
                    else if (state == CellState.Unburned)
                    {
                        desiredStroke = appearance.NormalStroke;

                        if (temperature >= 40 && appearance.CanBurn)
                        {
                            double rise = temperature - appearance.AmbientTemperature;
                            double riseToIgnition = appearance.IgnitionTemperature - appearance.AmbientTemperature;
                            double fraction = Math.Clamp(rise / riseToIgnition, 0, 1);
                            int index = (int)(fraction * (heatTint.Length - 1));
                            desiredFill = heatTint[index];
                        }
                    }
                    if (!ReferenceEquals(cellRect.Fill, desiredFill))
                    {
                        cellRect.Fill = desiredFill;
                    }

                    if (!ReferenceEquals(cellRect.Stroke, desiredStroke))
                    {
                        cellRect.Stroke = desiredStroke;
                    }

                    cellRect.ToolTip = $"{appearance.ElementName} {state}\nTemperature: {temperature:F0} °C";
                }
            }
        }


        private void RefreshGrid()
        {

            TimeSpan elapsed = TimeSpan.FromSeconds(building.StepNumber * building.SecondsPerStep);
            SimulationFrameNumberText.Text = $"Step {building.StepNumber} or {elapsed.TotalMinutes:0.#} minutes passed";
            for (int floorNumber = 0; floorNumber < building.FloorCount; floorNumber++)
            {
                if (singleFloorView && floorNumber != currentFloorNumber)
                {
                    continue;
                }
                Floor floor = building.GetFloor(floorNumber);
                Rectangle[,] rectangles = floorRectangles[floorNumber];

                for (int y = 0; y < floor.Height; y++)
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Cell cell = floor.GetCell(x, y);
                        Rectangle cellRect = rectangles[x, y];
                        Brush? desiredColour = null;
                        Brush desiredFill;
                        cellRect.ToolTip = null;

                        if (cell.Element is Outside)
                        {
                            cellRect.Visibility = Visibility.Hidden;
                            continue;
                        }
                        cellRect.Visibility = Visibility.Visible;

                        cellRect.ToolTip = $"{cell.Element.GetType().Name} {cell.State}\nTemperature: {cell.Temperature:F0} °C";

                        if (cell.State == CellState.Burning)
                        {
                            if (building.currentFireType is FlammableLiquidFire)
                            {
                                desiredFill = Brushes.Red;
                            }
                            else if (building.currentFireType is CookingOilFire)
                            {
                                desiredFill = Brushes.Gold;
                            }
                            else
                            {
                                desiredFill = Brushes.Orange; //solid combustible fire
                            }
                        }
                        else if (cell.State == CellState.BurnedOut)
                        {
                            double remaingingHeat = cell.Temperature - cell.AmbientTemp;
                            double fraction = Math.Clamp(remaingingHeat / (cell.BurningTemp - cell.AmbientTemp), 0, 1);

                            int index = (int)(fraction * (charcoalTint.Length - 1));
                            desiredFill = charcoalTint[index];
                        }
                        else if (cell.Element is Wall)
                        {
                            desiredFill = Brushes.DimGray;
                        }
                        else if (cell.Element is Stairwell)
                        {
                            desiredFill = Brushes.SteelBlue;
                        }
                        else if (cell.Element is Exit)
                        {
                            desiredFill = Brushes.ForestGreen;
                        }
                        else if (cell.Element is FireDoor)
                        {
                            desiredFill = Brushes.Crimson;
                        }
                        else if (cell.Element is Furniture)
                        {
                            desiredFill = Brushes.SaddleBrown;
                        }
                        else if (cell.Element is Kitchen)
                        {
                            desiredFill = Brushes.Beige;
                        }
                        else if (cell.Element is ElectricalObject)
                        {
                            desiredFill = Brushes.DarkOrchid;
                        }
                        else if (cell.Element is Door)
                        {
                            desiredFill = Brushes.Tan;
                        }
                        else if (cell.Element is Carpet)
                        {
                            desiredFill = Brushes.RosyBrown;
                            desiredColour = gridColour;
                        }
                        else if (cell.Element is Vinyl)
                        {
                            desiredFill = Brushes.LightSlateGray;
                            desiredColour = gridColour;
                        }
                        else
                        {
                            desiredFill = Brushes.LightGray;
                            if (cell.Element is OpenFloor)
                            {
                                desiredColour = gridColour;
                            }
                        }

                        if (cell.State == CellState.Unburned && cell.Temperature >= 40 && cell.Element.Flammability > 0)
                        {
                            double rise = cell.Temperature - cell.AmbientTemp;
                            double riseToIgnition = cell.Element.IgnitionTemperature - cell.AmbientTemp;
                            double fraction = Math.Clamp(rise / riseToIgnition, 0, 1);

                            int index = (int)(fraction * (heatTint.Length - 1));
                            desiredFill = heatTint[index];
                        }
                        if (!ReferenceEquals(cellRect.Fill, desiredFill))
                        {
                            cellRect.Fill = desiredFill;
                        }
                        if (!ReferenceEquals(cellRect.Stroke, desiredColour))
                        {
                            cellRect.Stroke = desiredColour;
                        }
                    }
                }
            }
            foreach (var position in currentPath)
            {
                Rectangle[,] routeFloor = floorRectangles[position.floorNumber];
                routeFloor[position.x, position.y].Fill = Brushes.Cyan;
            }

            if (personFloorNumber >= 0 && personX >= 0 && personY >= 0)
            {
                Rectangle[,] personFloor = floorRectangles[personFloorNumber];
                personFloor[personX, personY].Fill = Brushes.Magenta;
            }

            UpdateRouteInfo();
            UpdateFloorOverview();
        }
        private void UpdateRouteInfo(OwnHashtable<(int floorNumber, int x, int y), (CellState state, double temperature)>? recordedFrame = null)
        {
            if (currentPath.Count == 0)
            {
                RouteInfo.Text = "";
                return;
            }

            List<string> information = new List<string>();
            information.Add($"Route to leave building requires {currentPath.Count-1} steps");

            for (int i = 0; i < currentPath.Count - 1; i++)
            {
                var curCell = currentPath[i];
                var futureCell = currentPath[i + 1];

                if (curCell.floorNumber != futureCell.floorNumber)
                {
                    string direction = "down";
                    if (curCell.floorNumber < futureCell.floorNumber)
                    {
                        direction = "up";
                    }

                    string instruction = $"Take the stairs at ({curCell.x}, {curCell.y}) {direction} to floor {futureCell.floorNumber}.";
                    Rectangle[,] stairFloor = floorRectangles[curCell.floorNumber];
                    Rectangle stairRect = stairFloor[curCell.x, curCell.y];
                    stairRect.ToolTip = $"{stairRect.ToolTip}\n{instruction}";
                    information.Add(instruction);
                }
            }

            foreach (var cell in currentPath)
            {
                CellState state;

                if (recordedFrame is null)
                {
                    Floor floor = building.GetFloor(cell.floorNumber);
                    state = floor.GetCell(cell.x, cell.y).State;
                }
                else
                {
                    state = recordedFrame[cell].state;
                }

                if (state == CellState.Burning)
                {
                    information.Add("Be careful you are going through fire");
                    break;
                }
            }
            RouteInfo.Text = string.Join(Environment.NewLine, information);
        }

        private void ChangePlaybackStep(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (programUpdatingPlaybackSlider || currentRunId == -1)
            {
                return;
            }

            timer.Stop();

            if (singleFloorView)
            {
                RefreshFloorView(false);
            }

            int stepNumber = (int)e.NewValue;

            if (stepNumber == PlaybackSlider.Maximum)
            {
                playbackStepNum = -1;
                if (evacuationPathRequested)
                {
                    currentPath = EvacuationPathFinder.PathFinding(
                        building, personFloorNumber, personX, personY);
                }
                RefreshGrid();
            }
            else
            {
                ShowRecordedStep(stepNumber);
            }
        }
        private void ChangeStepDelay(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (timer == null)
            {
                return;
            }
            timer.Interval = TimeSpan.FromMilliseconds(e.NewValue);
        }

        private void StartRecordingForDB()
        {
            int originFloor = -1;
            int originX = -1;
            int originY = -1;

            for (int floorNumber = 0; floorNumber < building.FloorCount; floorNumber++)
            {
                Floor floor = building.GetFloor(floorNumber);

                for (int y = 0; y < floor.Height; y++)
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Cell cell = floor.GetCell(x, y);
                        if (cell.State == CellState.Burning && originFloor == -1)
                        {
                            originFloor = floorNumber;
                            originX = x;
                            originY = y;
                        }
                    }
                }
            }

            currentRunId = repo.StartRun(currentLayoutId, 1, originFloor, originX, originY);
            repo.SaveFrame(currentRunId, building.StepNumber, building);
        }

        private void ClickStartSimulationButton(object sender, RoutedEventArgs e)
        {
            if (!runningSim)
            {
                if (AutomaticKitchenIgnition.IsChecked == true && !IgniteRandomCell(false))
                {
                    return;
                }
                else if (AutomaticElectricalIgnition.IsChecked == true && !IgniteRandomCell(true))
                {
                    return;
                }

                StartRecordingForDB();
                runningSim = true;
                ManualIgnition.IsEnabled = false;
                AutomaticKitchenIgnition.IsEnabled = false;
                AutomaticElectricalIgnition.IsEnabled = false;
                FireTypeSelector.IsEnabled = false;
            }

            currentPath.Clear();
            evacuationPathRequested = false;
            playbackStepNum = -1;
            timer.Start();
            RefreshFloorView(true);
        }

        private void ClickPauseSimulationButton(object sender, RoutedEventArgs e)
        {
            timer.Stop();
            RefreshFloorView(false);
        }

        private void ClickResetSimulationButton(object sender, RoutedEventArgs e)
        {
            LoadSelectedBuilding(pathToBuildings);
        }

        private bool WhichFloorClicked(Point pos, out int floorNumber, out int x, out int y)
        {
            floorNumber = -1;
            x = -1;
            y = -1;

            for (int i = 0; i < building.FloorCount; i++)
            {
                if (singleFloorView && i != currentFloorNumber)
                {
                    continue;
                }
                Floor floor = building.GetFloor(i);
                int top = 0;

                if (!singleFloorView)
                {
                    top = GetFloorTop(i);
                }
                int bottom = top + floor.Height * cellSize;

                if (pos.Y >= top && pos.Y < bottom)
                {
                    if (pos.X < 0 || pos.X >= floor.Width * cellSize)
                    {
                        return false;
                    }
                    floorNumber = i;
                    x = (int)(pos.X / cellSize);
                    y = (int)((pos.Y - top )/ cellSize);
                    return true;
                }
            }
            return false;
        }

        private void BurnFloorButton(object sender, MouseButtonEventArgs e)
        {
            Point pos = e.GetPosition(FloorCanvas);
            int floorNumber;
            int x;
            int y;

            if (!WhichFloorClicked(pos, out floorNumber, out x, out y))
            {
                System.Media.SystemSounds.Beep.Play();
                return;
            }
            else if (floorNumber == personFloorNumber && x == personX && y == personY)
            {
                System.Media.SystemSounds.Beep.Play();
                MessageBox.Show("You can't just burn the person already");
                return;
            }
            else if (ManualIgnition.IsChecked == false)
            {
                System.Media.SystemSounds.Beep.Play();
                MessageBox.Show("You can't manually start a fire when an automatic fire is selected");
                return;
            }
            else if (PlaybackSlider.Value < PlaybackSlider.Maximum)
            {
                System.Media.SystemSounds.Beep.Play();
                MessageBox.Show("To start a fire, return to the live simulation");
                return;
            }

            Floor floor = building.GetFloor(floorNumber);
            floor.Ignite(x, y);
            if (floor.GetCell(x, y).State == CellState.Burning)
            {
                currentFloorNumber = floorNumber;
                currentPath.Clear();
                evacuationPathRequested = false;
                RefreshFloorView(true);
            }
        }

        private void PlacePersonButton(object sender, MouseButtonEventArgs e)
        {
            Point pos = e.GetPosition(FloorCanvas);
            int floorNumber;
            int x;
            int y;

            if (!WhichFloorClicked(pos, out floorNumber, out x, out y))
            {
                System.Media.SystemSounds.Beep.Play();
                return;
            }
            if (timer.IsEnabled && floorNumber != currentFloorNumber)
            {
                return;
            }

            Floor floor = building.GetFloor(floorNumber);
            if (!floor.GetCell(x, y).Element.canBePassedThrough)
            {
                System.Media.SystemSounds.Beep.Play();
                return;
            }

            personFloorNumber = floorNumber;
            personX = x;
            personY = y;
            currentPath.Clear();
            evacuationPathRequested = false;
            RouteInfo.Text = "";

            if (playbackStepNum >= 0)
            {
                ShowRecordedStep(playbackStepNum);
            }
            else
            {
                RefreshGrid();
            }
        }

        private void ClickShowEvacPathButton(object sender, RoutedEventArgs e)
        {
            timer.Stop();
            
            if (personFloorNumber == -1 || personX == -1 || personY == -1)
            {
                MessageBox.Show("Please select the person's location first by right clicking a tile on the floor");
                return;
            }

            evacuationPathRequested = true;

            if (playbackStepNum >= 0)
            {
                ShowRecordedStep(playbackStepNum);
            }
            else
            {
                RefreshFloorView(false);
                currentPath = EvacuationPathFinder.PathFinding(building, personFloorNumber, personX, personY);
                RefreshGrid();
                if (currentPath.Count == 0) RouteInfo.Text = "No route to exit is possible from this location";
            }
        }

        private List<(int floorNumber, int x, int y)> FindIgnitionCells(bool electricalButtonPressed)
        {
            List<(int floorNumber, int x, int y)> cellsToIgnite = new List<(int floorNumber, int x, int y)>();

            for (int floorNumber = 0; floorNumber < building.FloorCount; floorNumber++)
            {
                Floor floor = building.GetFloor(floorNumber);

                for (int y = 0; y < floor.Height; y++)
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Cell cell = floor.GetCell(x, y);
                        if (electricalButtonPressed && cell.Element is ElectricalObject)
                        {
                            cellsToIgnite.Add((floorNumber, x, y));
                        }
                        else if (!electricalButtonPressed && cell.Element is Kitchen)
                        {
                            cellsToIgnite.Add((floorNumber, x, y));
                        }
                    }
                }
            }
            return cellsToIgnite;
        }

        private bool IgniteRandomCell(bool electricalButtonPressed)
        {
            var cellsToIgnite = FindIgnitionCells(electricalButtonPressed);
            if (cellsToIgnite.Count == 0)
            {
                System.Media.SystemSounds.Beep.Play();
                if (electricalButtonPressed) MessageBox.Show("There are no electrical cells");
                else MessageBox.Show("There are no kitchen cells or they've all burnt away");
                return false;
            }

            int location = RandomFire.Next(cellsToIgnite.Count);
            var aboutToIgniteKitchenCell = cellsToIgnite[location];
            Floor floor = building.GetFloor(aboutToIgniteKitchenCell.floorNumber);
            floor.Ignite(aboutToIgniteKitchenCell.x, aboutToIgniteKitchenCell.y);
            currentFloorNumber = aboutToIgniteKitchenCell.floorNumber;

            return true;
        }
    }
}
