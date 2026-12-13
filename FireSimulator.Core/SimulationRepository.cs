using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;

namespace FireSimulator.Core
{
    public class SimulationRepository
    {
        private readonly SqliteConnection connection;
        public SimulationRepository(string databasePath)
        {
            connection = new SqliteConnection($"Data Source={databasePath};Foreign Keys=True");
            connection.Open();
            CreateTables();
        }

        private void CreateTables()
        {
            string sql = """
                CREATE TABLE IF NOT EXISTS BuildingLayout
                (
                    LayoutId INTEGER PRIMARY KEY,
                    Name TEXT,
                    Width INTEGER,
                    Height INTEGER,
                    LayoutData TEXT
                );

                CREATE TABLE IF NOT EXISTS SimulationRun
                (
                    RunId INTEGER PRIMARY KEY,
                    LayoutId INTEGER,
                    TimeStartedAt TEXT,
                    Seed INTEGER,
                    OriginFloor INTEGER,
                    OriginX INTEGER,
                    OriginY INTEGER,
                    FOREIGN KEY (LayoutId)
                        REFERENCES BuildingLayout(LayoutId)
                );

                CREATE TABLE IF NOT EXISTS Frame
                (
                    FrameId INTEGER PRIMARY KEY,
                    RunId INTEGER,
                    StepNumber INTEGER,
                    FOREIGN KEY (RunId)
                        REFERENCES SimulationRun(RunId)
                );

                CREATE TABLE IF NOT EXISTS CellStates
                (
                    FrameId INTEGER,
                    FloorNumber INTEGER,
                    X INTEGER,
                    Y INTEGER,
                    State INTEGER,
                    Temperature REAL,
                    PRIMARY KEY (FrameId, FloorNumber, X, Y),
                    FOREIGN KEY (FrameId)
                        REFERENCES Frame(FrameId)
                );
                """;

            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        public int SaveLayout(string name, int width, int height, string layoutData)
        {
            using SqliteCommand command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO BuildingLayout (Name, Width, Height, LayoutData)
                VALUES ($name, $width, $height, $layoutData);
                SELECT last_insert_rowid();
                """;

            command.Parameters.AddWithValue("$name", name);
            command.Parameters.AddWithValue("$width", width);
            command.Parameters.AddWithValue("$height", height);
            command.Parameters.AddWithValue("$layoutData", layoutData);
            int id = Convert.ToInt32(command.ExecuteScalar());
            return id;
        }

        public int StartRun(int layoutId, int seed, int originFloor, int originX, int originY)
        {
            using SqliteCommand command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO SimulationRun(LayoutId, TimeStartedAt, Seed, OriginFloor, OriginX, OriginY)
                VALUES ($layoutId, $timeStartedAt, $seed, $originFloor, $originX, $originY);
                SELECT last_insert_rowid();
                """;
            command.Parameters.AddWithValue("$layoutId", layoutId);
            command.Parameters.AddWithValue("$timeStartedAt", DateTime.UtcNow.ToString("o"));
            command.Parameters.AddWithValue("$seed", seed);
            command.Parameters.AddWithValue("$originFloor", originFloor);
            command.Parameters.AddWithValue("$originX", originX);
            command.Parameters.AddWithValue("$originY", originY);
            int id = Convert.ToInt32(command.ExecuteScalar());
            return id;
        }

        public void SaveFrame(int runId, int stepNumber, Building building)
        {
            using SqliteTransaction transaction = connection.BeginTransaction();

            using SqliteCommand frameCommand = connection.CreateCommand();
            frameCommand.Transaction = transaction;

            frameCommand.CommandText = """
                INSERT INTO Frame (RunId, StepNumber)
                VALUES ($runId, $stepNumber);
                SELECT last_insert_rowid();
                """;

            frameCommand.Parameters.AddWithValue("$runId", runId);
            frameCommand.Parameters.AddWithValue("$stepNumber", stepNumber);

            int frameId = Convert.ToInt32(frameCommand.ExecuteScalar());

            using SqliteCommand cellCommand = connection.CreateCommand();
            cellCommand.Transaction = transaction;

            cellCommand.CommandText = """
                INSERT INTO CellStates(FrameId, FloorNumber, X, Y, State, Temperature)
                VALUES ($frameId, $floorNumber, $x, $y, $state, $temperature);
                """;

            cellCommand.Parameters.AddWithValue("$frameId", frameId);
            cellCommand.Parameters.AddWithValue("$floorNumber", 0);
            cellCommand.Parameters.AddWithValue("$x", 0);
            cellCommand.Parameters.AddWithValue("$y", 0);
            cellCommand.Parameters.AddWithValue("$state", 0);
            cellCommand.Parameters.AddWithValue("$temperature", 0.0);

            for (int floorNumber = 0; floorNumber < building.FloorCount; floorNumber++)
            {
                Floor floor = building.GetFloor(floorNumber);
                cellCommand.Parameters["$floorNumber"].Value = floorNumber;

                for (int y = 0; y < floor.Height; y++)//we gonna reuse the same commands instead of creating hundreds of separate commands
                {
                    for (int x = 0; x < floor.Width; x++)
                    {
                        Cell cell = floor.GetCell(x, y);
                        cellCommand.Parameters["$x"].Value = x;
                        cellCommand.Parameters["$y"].Value = y;
                        cellCommand.Parameters["$state"].Value = (int)cell.State;
                        cellCommand.Parameters["$temperature"].Value = cell.Temperature;
                        cellCommand.ExecuteNonQuery();
                    }
                }
            }
            transaction.Commit();
        }

        public OwnHashtable<(int floorNumber, int x, int y), (CellState state, double temperature)> LoadFrame(int runId, int stepNumber, int selectedFloor = -1)
        {
            OwnHashtable<(int floorNumber, int x, int y), (CellState state, double temperature)> states = new OwnHashtable<(int floorNumber, int x, int y), (CellState state, double temperature)>();
            using SqliteCommand command = connection.CreateCommand();

            command.CommandText = """
                SELECT CellStates.FloorNumber, CellStates.X, CellStates.Y, CellStates.State, CellStates.Temperature
                FROM CellStates
                INNER JOIN Frame on CellStates.FrameId = Frame.FrameID
                WHERE Frame.RunId = $runId
                AND Frame.StepNumber = $stepNumber
                AND ($selectedFloor = -1 OR CellStates.FloorNumber = $selectedFloor)
                """;

            command.Parameters.AddWithValue("$runId", runId);
            command.Parameters.AddWithValue("$stepNumber", stepNumber);
            command.Parameters.AddWithValue("$selectedFloor", selectedFloor);

            using SqliteDataReader reader = command.ExecuteReader();

            while (reader.Read())
            {
                int floorNumber = reader.GetInt32(0);
                int x = reader.GetInt32(1);
                int y = reader.GetInt32(2);
                CellState state = (CellState)reader.GetInt32(3);
                double temperature = reader.GetDouble(4);
                states.Add((floorNumber, x, y), (state, temperature));
            }
            return states;
        }
    }
}