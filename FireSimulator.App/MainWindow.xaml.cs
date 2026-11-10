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
        private int cellSize = 20;
        private Rectangle[,] rectangles = new Rectangle[0, 0];
        private DispatcherTimer timer;
        private string pathToBuildings = "FloorPlans/Building2";
        private bool runningSim = false;
        private TextBlock[] OverviewOfFloor;

        public MainWindow()
        {
            InitializeComponent();

            building = FloorPlanLoader.LoadBuilding(pathToBuildings, 1);
            Title = $"Fire Simulator - {building.FloorCount} floors loaded";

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

                for (int y = 0; y < floor.Height; y++)
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Cell cell = floor.GetCell(x, y);
                        if (cell.State == CellState.Burning)
                        {
                            burningCellCount++;
                        }
                    }
                }
                OverviewOfFloor[floorNumber].Text = $"Floor {floorNumber} has {burningCellCount} burning cells";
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
            rectangles = new Rectangle[floor.Width, floor.Height];

            for (int y = 0; y < floor.Height; y++)
            {
                for (int x = 0; x < floor.Width; x++)
                {
                    Rectangle cellRect = new Rectangle();
                    cellRect.Width = cellSize;
                    cellRect.Height = cellSize;
                    cellRect.Stroke = Brushes.DarkGray;
                    Canvas.SetLeft(cellRect, x * cellSize);
                    Canvas.SetTop(cellRect, y * cellSize);
                    FloorCanvas.Children.Add(cellRect);
                    rectangles[x, y] = cellRect;
                }
            }
        }

        private void RefreshGrid()
        {
            Floor floor = building.GetFloor(currentFloorNumber);

            for (int y = 0; y < floor.Height; y++)
            {
                for (int x = 0; x < floor.Width; x++)
                {
                    Cell cell = floor.GetCell(x, y);
                    Rectangle cellRect = rectangles[x, y];
                    cellRect.ToolTip = null;

                    if (cell.Element is Outside)
                    {
                        cellRect.Visibility = Visibility.Hidden;
                        continue;
                    }
                    
                    cellRect.Visibility = Visibility.Visible;

                    if (cell.State == CellState.Burning)
                    {
                        cellRect.Fill = Brushes.Orange;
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
                    else if (cell.Element is OpenFloor && cell.Element.Flammability == 0.6) //door
                    {
                        cellRect.Fill = Brushes.Tan;
                    }
                    else
                    {
                        cellRect.Fill = Brushes.LightGray;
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
                    rectangles[curCell.x, curCell.y].ToolTip = instruction;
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
                if (AutomaticIgnition.IsChecked == true && !IgniteRandomKitchenCell())
                {
                    return;
                }

                runningSim = true;
                ManualIgnition.IsEnabled = false;
                AutomaticIgnition.IsEnabled = false;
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
            AutomaticIgnition.IsEnabled = true;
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
            else if (AutomaticIgnition.IsChecked == true)
            {
                System.Media.SystemSounds.Beep.Play();
                MessageBox.Show("You can't manually start a fire when automatic kitchen fire is selected");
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

        private List<(int floorNumber, int x, int y)> FindKitchenCells()
        {
            List<(int floorNumber, int x, int y)> kitchens = new();

            for (int floorNumber = 0; floorNumber < building.FloorCount; floorNumber++)
            {
                Floor floor = building.GetFloor(floorNumber);

                for (int y = 0; y < floor.Height; y++)
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Cell cell = floor.GetCell(x, y);
                        if (cell.Element is Kitchen && cell.State == CellState.Unburned)
                        {
                            kitchens.Add((floorNumber, x, y));
                        }
                    }
                }
            }
            return kitchens;
        }

        private bool IgniteRandomKitchenCell()
        {
            var kitchens = FindKitchenCells();
            if (kitchens.Count == 0)
            {
                System.Media.SystemSounds.Beep.Play();
                MessageBox.Show("There are no kitchen cells or they've all burnt away");
                return false;
            }

            int location = RandomFire.Next(kitchens.Count);
            var aboutToIgniteKitchenCell = kitchens[location];
            Floor floor = building.GetFloor(aboutToIgniteKitchenCell.floorNumber);
            floor.Ignite(aboutToIgniteKitchenCell.x, aboutToIgniteKitchenCell.y);

            return true;
        }
    }
}