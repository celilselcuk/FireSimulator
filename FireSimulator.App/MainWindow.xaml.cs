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




namespace FireSimulator.App
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {

        private Random RandomFire = new Random(1);
        private Building building;
        private int currentFloorNumber = 0;
        private int personFloorNumber = -1;
        private int personX = -1;
        private int personY = -1;
        private List<(int floorNumber, int x, int y)> currentPath = new();
        private int cellSize = 12;
        private SolidColorBrush gridColour = new SolidColorBrush(Color.FromRgb(200, 200, 200));
        private Rectangle[,] rectangles = new Rectangle[0, 0];
        private DispatcherTimer timer;
        private string pathToBuildings = System.IO.Path.Combine(AppContext.BaseDirectory, "FloorPlans", "Building2");
        private bool runningSim = false;
        private TextBlock[] OverviewOfFloor;

        public MainWindow()
        {
            InitializeComponent();

            building = FloorPlanLoader.LoadBuilding(pathToBuildings, 1);
            Title = $"Fire Simulator - {building.FloorCount} floors loaded";

            FireTypeSelector.DisplayMemberPath = nameof(FireType.Name);
            FireTypeSelector.Items.Add(building.currentFireType);
            FireTypeSelector.Items.Add(new FlammableLiquidFire());
            FireTypeSelector.Items.Add(new CookingOilFire());
            FireTypeSelector.SelectedIndex = 0;
            FireTypeSelector.SelectionChanged += ChangeFireType;

            CreateGrid();
            CreateFloorOverview();
            RefreshGrid();

            for (int floorNumber = building.FloorCount - 1; floorNumber >= 0; floorNumber--)
            {
                Button switchFloorButton = new Button();
                switchFloorButton.Content = $"Floor {floorNumber}";
                switchFloorButton.Tag = floorNumber;
                switchFloorButton.Click += ClickSwitchFloorButton;
                ControlPanel.Children.Add(switchFloorButton);
            }

            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(StepDelaySlider.Value);
            timer.Tick += TimeTicker;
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

        private void UpdateFloorOverview()
        {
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
                        if (cell.State == CellState.Burning)
                        {
                            burningCellCount++;
                        }
                        else if (cell.State == CellState.Unburned && cell.Element is not Outside)
                        {
                            if (!maxUnburnedTemp.HasValue || cell.Temperature > maxUnburnedTemp.Value)
                            {
                                maxUnburnedTemp = cell.Temperature;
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
                    double minutes = step * ((double)building.SecondsPerStep / 60.0);
                    flashoverText = $"Step {step} ({minutes:0.#} min)";
                }
                OverviewOfFloor[floorNumber].Text = $"Floor {floorNumber} has {burningCellCount} burning cells\n Max unburned: {tempText}\n Flashover indicator: {flashoverText}";
            }
        }
        private void TimeTicker(object sender, EventArgs e)
        {
            building.Step();
            RefreshGrid();
        }

        private void ClickSwitchFloorButton(object sender, RoutedEventArgs e)
        {
            Button clicked = (Button)sender;
            currentFloorNumber = (int)clicked.Tag;
            RefreshGrid();
        }
        private void CreateGrid()
        {
            Floor floor = building.GetFloor(currentFloorNumber);
            FloorCanvas.Width = floor.Width * cellSize;
            FloorCanvas.Height = floor.Height * cellSize;
            rectangles = new Rectangle[floor.Width, floor.Height];

            for (int y = 0; y < floor.Height; y++)
            {
                for (int x = 0; x < floor.Width; x++)
                {
                    Rectangle cellRect = new Rectangle();
                    cellRect.Width = cellSize;
                    cellRect.Height = cellSize;
                    //cellRect.Stroke = Brushes.DarkGray;
                    Canvas.SetLeft(cellRect, x * cellSize);
                    Canvas.SetTop(cellRect, y * cellSize);
                    FloorCanvas.Children.Add(cellRect);
                    rectangles[x, y] = cellRect;
                }
            }
        }

        private void RefreshGrid()
        {
            TimeSpan elapsed = TimeSpan.FromSeconds(building.StepNumber * building.SecondsPerStep);
            SimulationFrameNumberText.Text = $"Step {building.StepNumber} or {elapsed.TotalMinutes:0.#} min";            
            Floor floor = building.GetFloor(currentFloorNumber);

            for (int y = 0; y < floor.Height; y++)
            {
                for (int x = 0; x < floor.Width; x++)
                {
                    Cell cell = floor.GetCell(x, y);
                    Rectangle cellRect = rectangles[x, y];
                    cellRect.Stroke = null;
                    cellRect.ToolTip = null;

                    if (cell.Element is Outside)
                    {
                        cellRect.Visibility = Visibility.Hidden;
                        continue;
                    }
                    cellRect.Visibility = Visibility.Visible;

                    cellRect.ToolTip = $"{cell.Element.GetType().Name} · {cell.State}\nTemperature: {cell.Temperature:F0} °C";

                    if (cell.State == CellState.Burning)
                    {
                        if (building.currentFireType is FlammableLiquidFire)
                        {
                            cellRect.Fill = Brushes.Red;
                        }
                        else if (building.currentFireType is CookingOilFire)
                        {
                            cellRect.Fill = Brushes.Gold;
                        }
                        else
                        {
                            cellRect.Fill = Brushes.Orange; //solid fuel fire
                        }
                    }
                    else if (cell.State == CellState.BurnedOut)
                    {
                        cellRect.Fill = Brushes.Black;
                    }
                    else if (cell.Element is Wall)
                    {
                        cellRect.Fill = Brushes.DimGray;
                    }
                    else if (cell.Element is Stairwell)
                    {
                        cellRect.Fill = Brushes.SteelBlue;
                    }
                    else if (cell.Element is Exit)
                    {
                        cellRect.Fill = Brushes.ForestGreen;
                    }
                    else if (cell.Element is FireDoor)
                    {
                        cellRect.Fill = Brushes.Crimson;
                    }
                    else if (cell.Element is OpenFloor && cell.Element.Flammability == 0.8) //furniture
                    {
                        cellRect.Fill = Brushes.SaddleBrown;
                    }
                    else if (cell.Element is Kitchen)
                    {
                        cellRect.Fill = Brushes.Beige;
                    }
                    else if (cell.Element is ElectricalObject)
                    {
                        cellRect.Fill = Brushes.DarkOrchid;
                    }
                    else if (cell.Element is OpenFloor && cell.Element.Flammability == 0.6) //door
                    {
                        cellRect.Fill = Brushes.Tan;
                    }
                    else
                    {
                        cellRect.Fill = Brushes.LightGray;
                        if (cell.Element is OpenFloor)
                        {
                            cellRect.Stroke = gridColour;
                        }
                    }
                }
            }
            foreach (var position in currentPath)
            {
                if (position.floorNumber == currentFloorNumber)
                {
                    rectangles[position.x, position.y].Fill = Brushes.Cyan;
                }
            }

            if (personFloorNumber == currentFloorNumber && personX != -1 && personY != -1)
            {
                rectangles[personX, personY].Fill = Brushes.Magenta;
            }

            UpdateRouteInfo();
            UpdateFloorOverview();
        }

        private void UpdateRouteInfo()
        {
            if (currentPath.Count == 0)
            {
                RouteInfo.Text = "";
                return;
            }

            List<string> information = new List<string>();
            information.Add($"Route to leave building requires {currentPath.Count} steps");

            for (int i = 0; i < currentPath.Count - 1; i++)
            {
                var curCell = currentPath[i];
                var futureCell = currentPath[i + 1];

                if (curCell.floorNumber == currentFloorNumber && curCell.floorNumber != futureCell.floorNumber)
                {
                    string direction = "down";
                    if (curCell.floorNumber < futureCell.floorNumber)
                    {
                        direction = "up";
                    }

                    string instruction = $"Take the stairs at ({curCell.x}, {curCell.y}) {direction} to floor {futureCell.floorNumber}.";
                    Rectangle stairRect = rectangles[curCell.x, curCell.y];
                    stairRect.ToolTip = $"{stairRect.ToolTip}\n{instruction}";
                    information.Add(instruction);
                }
            }

            foreach (var cell in currentPath)
            {
                Floor floor = building.GetFloor(cell.floorNumber);
                if (floor.GetCell(cell.x, cell.y).State == CellState.Burning)
                {
                    MessageBox.Show("be careful ur going through fire");
                    break;
                }
            }
            RouteInfo.Text = string.Join(Environment.NewLine, information);
        }

        private void ChangeStepDelay(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (timer == null)
            {
                return;
            }
            timer.Interval = TimeSpan.FromMilliseconds(e.NewValue);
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

                runningSim = true;
                ManualIgnition.IsEnabled = false;
                AutomaticKitchenIgnition.IsEnabled = false;
                AutomaticElectricalIgnition.IsEnabled = false;
                FireTypeSelector.IsEnabled = false;
            }

            currentPath.Clear();
            RefreshGrid();
            timer.Start();
        }

        private void ClickPauseSimulationButton(object sender, RoutedEventArgs e)
        {
            timer.Stop();
        }

        private void ClickResetSimulationButton(object sender, RoutedEventArgs e)
        {
            timer.Stop();
            building = FloorPlanLoader.LoadBuilding(pathToBuildings, 1);
            currentPath.Clear();
            personFloorNumber = -1;
            personX = -1;
            personY = -1;
            runningSim = false;
            ManualIgnition.IsEnabled = true;
            AutomaticKitchenIgnition.IsEnabled = true;
            AutomaticElectricalIgnition.IsEnabled = true;
            FireTypeSelector.SelectedIndex = 0;
            FireTypeSelector.IsEnabled = true;
            RefreshGrid();
        }

        private void BurnFloorButton(object sender, MouseButtonEventArgs e)
        {
            Point pos = e.GetPosition(FloorCanvas);
            int x = (int)(pos.X / cellSize); //divide by cellsize to convert back to 20 by 15 ratio cus the canvas is 400 by 300 rn
            int y = (int)(pos.Y / cellSize);
            Floor floor = building.GetFloor(currentFloorNumber);

            if ((x < 0 || x >= floor.Width) || (y < 0 || y >= floor.Height))
            {
                System.Media.SystemSounds.Beep.Play();
                MessageBox.Show("You cant burn the screen gng");
                return;
            }
            else if (currentFloorNumber == personFloorNumber && x == personX && y == personY)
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
            else
            {
                floor.Ignite(x, y);
                currentPath.Clear();
                RefreshGrid();
            }
        }

        private void PlacePersonButton(object sender, MouseButtonEventArgs e)
        {
            Point pos = e.GetPosition(FloorCanvas);
            int x = (int)(pos.X / cellSize); //divide by cellsize to convert back to 20 by 15 ratio cus the canvas is 400 by 300 rn
            int y = (int)(pos.Y / cellSize);
            Floor floor = building.GetFloor(currentFloorNumber);

            if ((x < 0 || x >= floor.Width) || (y < 0 || y >= floor.Height))
            {
                System.Media.SystemSounds.Beep.Play();
                MessageBox.Show("Pick a tile silly");
                return;
            }
            if (!floor.GetCell(x, y).Element.canBePassedThrough)
            {
                System.Media.SystemSounds.Beep.Play();
                MessageBox.Show("A person can't spawn in a wall");
                return;
            }
            else
            {
                personFloorNumber = currentFloorNumber;
                personX = x;
                personY = y;
                currentPath.Clear(); // we use clear to remove old route generated before fire spread and refreshgrid to repaint the floor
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

            currentPath = EvacuationPathFinder.PathFinding(building, personFloorNumber, personX, personY);
            RefreshGrid();
            if (currentPath.Count == 0) RouteInfo.Text = "No route to exit is possible from this location";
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
                MessageBox.Show("There are no kitchen cells or they've all burnt away");
                return false;
            }

            int location = RandomFire.Next(cellsToIgnite.Count);
            var aboutToIgniteKitchenCell = cellsToIgnite[location];
            Floor floor = building.GetFloor(aboutToIgniteKitchenCell.floorNumber);
            floor.Ignite(aboutToIgniteKitchenCell.x, aboutToIgniteKitchenCell.y);

            return true;
        }
    }
}