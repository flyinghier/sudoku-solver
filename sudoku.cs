int[,] startingBoard = {
	{ 3,0,0, 0,0,0, 0,7,0},
	{ 6,5,7, 0,0,0, 1,0,0},
	{ 0,0,0, 0,3,2, 0,9,0},

	{ 0,6,8, 0,2,3, 0,0,0},
	{ 0,3,0, 0,0,0, 0,1,0},
	{ 0,0,0, 8,1,0, 2,4,0},

	{ 0,7,0, 3,8,0, 0,0,0},
	{ 0,0,2, 0,0,0, 3,8,5},
	{ 0,8,0, 0,0,0, 0,0,9}
};
Sudoku.Solver solver = new(startingBoard);

Console.Clear();
solver.board.Print();

solver.Solve();

solver.board.Print();

namespace Sudoku
{
	class Solver(int[,] startingBoard)
    {

		public GameBoard board = new(startingBoard);

        public void PrintBoard()
		{
			board.Print();
		}

		public void Solve()
		{
			// Could be more efficient with some algorithms to start with whatever has the fewest option
			// Fewest on the board or fewest in a group. Would need to track that on the board/group
			// Loop through each cell by iterating fully through one array and running the algorithms
			bool triedEverything = false;
			while (!triedEverything)
			{
				try
				{
					if (!SetCellsWithSingleOption())
						if (!SetSolosByGroup())
							if (!RandomGuess())
								triedEverything = true;
				}
				catch (SolveImpossibleException)
				{
					if (MyBoardStack.Count == 0) break;
					(board,OptIndex) = MyBoardStack.Pop();
				}
			}
			if (!board.CheckIfSolved())
				Console.WriteLine("Unable to solve; improve on your methods");
			else
				Console.WriteLine("Success!");
		}

		/// <summary>
		/// Loop through all cells and set any with just one option to that value 
		/// </summary>
		/// <returns>True if at least one cell was set this way</returns>
		private bool SetCellsWithSingleOption()
		{
			bool oneCellSet = false;
			foreach (Group group in board.MyRows.Values)
			{
				foreach (var cell in group)
				{
					if (cell.SetIfOnlyOneOption())
						oneCellSet = true;
				}
			}
			return oneCellSet;
		}

		/// <summary>
		/// Checks each group for cells that are the last option in that group and set them
		/// </summary>
		private bool SetSolosByGroup()
		{
			bool oneCellSet = false;
			if (board.MyRows.SetCellsWithSingleOption()) oneCellSet = true;
			if (board.MyColumns.SetCellsWithSingleOption()) oneCellSet = true;
			if (board.MySquares.SetCellsWithSingleOption()) oneCellSet = true;
			return oneCellSet;
		}

		private readonly Stack<(GameBoard, int)> MyBoardStack = new();
		int OptIndex = 0;
		private bool RandomGuess()
		{
			Console.WriteLine("About to guess at random so here's the current board state:");
			board.Print();
			int desperation = 2;
			while (desperation <= 9)
			{
				foreach (var group in board.MyRows.Values)
				{
					foreach (var cell in group)
					{
						var options = cell.Options;
						if (options.Count > 0 && options.Count <= desperation)
						{
							MyBoardStack.Push((board, OptIndex));
							board = new(board.CopyOfBoard());
							cell.MyValue = options.ToArray()[OptIndex];
							// We're going to need to backup multiple boards,
							// the cell we chose, and the option we chose
						}
					}
				}
				desperation++;
			}

			return true;
		}
		//Combos
		//Check each square/row/column for sets of numbers (for example, if only 2 squares can have a 4 and a 7 then only they can have a 4 or 7, so remove it from all other squares)
	}

	internal static class Helper
	{
		internal static int GetSquare(int row, int col)
		{
			int rowPart = 3 * (row / 3);
			int colPart = col / 3;
			return rowPart + colPart;
		}
	}

	internal class Cell(int value, int row, int col, Group rows, Group cols, Group squares)
	{
		public readonly int MyRow = row, MyCol = col, MySquare = Helper.GetSquare(row, col);

		private readonly Group CellsInRow = rows, CellsInCol = cols, CellsInSquare = squares;
		internal readonly HashSet<int> Options = [];
		private int _MyValue = value;
		public int MyValue
		{
			get { return _MyValue; }
			set
			{
				if (IsSet) throw new Exception($"Cannot set cell twice. Current: {_MyValue}, New: {value}");
				for (int i = 1; i <= 9; i++)
				{
					Remove(i);
				}
				_MyValue = value;
				CellsInRow.RemoveOption(value);
				CellsInCol.RemoveOption(value);
				CellsInSquare.RemoveOption(value);
			}
		}

		internal bool IsSet
		{
			get => MyValue != 0;
		}

		internal void Remove(int option)
		{
			if (IsSet) return;
			Options.Remove(option);
		}

		internal bool OptionIsValid(int option)
		{
			if (IsSet) return false;
			return Options.Contains(option);
		}

		/// <summary>
		/// Checks all options for the cell, and if only one option exists it will be set.
		/// </summary>
		/// <returns>True if the value was set, false otherwise.</returns>
		internal bool SetIfOnlyOneOption()
		{
			if (IsSet) return false;
			int found = 0;
			for (int option = 1; option <= 9; option++)
			{
				if (OptionIsValid(option))
				{
					if (found != 0) return false;
					found = option;
				}
			}
			if (found != 0)
			{
				MyValue = found;
				return true;
			}
			return false;
		}

		/// <summary>
		/// Checks all groups to see if only one cell in the group can be a given option
		/// if found, the cell is set to that option
		/// </summary>
		/// <param name="option">The number value to check for</param>
		internal void CheckOptionInGroups(int option)
		{
			CellsInRow.CheckOption(option);
			CellsInCol.CheckOption(option);
			CellsInSquare.CheckOption(option);
		}
	}

	internal class Group : List<Cell>
	{
		internal HashSet<int> AllValues
		{
			get
			{
				HashSet<int> groupValues = [];
				// Loop through all cells
				foreach (var cell in this)
				{
					groupValues.Add(cell.MyValue);
				}
				return groupValues;
			}
		}

		/// <summary>
		/// Clears all cells in the specified group of the provided option.
		/// Inteded to be used once a cell has been set to remove the option from other cells.
		/// </summary>
		/// <param name="option">The value to clear</param>
		/// <param name="group">The specified list of cells to clear the option from</param>
		internal void RemoveOption(int option)
		{
			foreach (Cell cell in this)
			{
				if (cell.OptionIsValid(option) && !cell.IsSet)
				{
					cell.Remove(option);
					if (cell.Options.Count == 0) throw new SolveImpossibleException();
					cell.CheckOptionInGroups(option);
				}
			}
		}

		/// <summary>
		/// Checks if only one cell in the group can hold the provided option
		/// and sets that cell if so
		/// </summary>
		/// <param name="option">The option to check for</param>
		internal void CheckOption(int option)
		{
			Cell? found = null;
			foreach (Cell cell in this)
			{
				if (cell.MyValue == option) return;
				if (!cell.IsSet && cell.OptionIsValid(option))
				{
					if (found is not null) return;
					found = cell;
				}
			}
			if (found is not null) found.MyValue = option;
		}
	}

	internal class Grouping : Dictionary<int, Group>
	{
		private ValueCollection Groups
		{
			get => Values;
		}

		internal bool SetCellsWithSingleOption()
		{
			bool oneCellSet = false;
			foreach (Group group in Groups)
			{
				foreach (var cell in group)
				{
					cell.SetIfOnlyOneOption();
				}
			}
			return oneCellSet;
		}

		internal void SetOptionsForGroup()
		{
			foreach (var group in Groups)
			{
				var groupValues = group.AllValues;
				
				HashSet<int> groupOptions = [];
				for (int i = 1; i <= 9; i++)
				{
					if (groupValues.Contains(i)) continue;
					groupOptions.Add(i);
				}

				foreach (var cell in group)
				{
					if (cell.IsSet) continue;
					if (cell.Options.Count == 0) cell.Options.UnionWith(groupOptions);
					cell.Options.ExceptWith(groupValues);
				}
			}
		}

		internal bool ValuesAreUnique()
		{
			foreach (var group in Groups)
			{
				if (group.AllValues.Count != 9) return false;
			}
			return true;
		}
	}

	internal class GameBoard
	{
		private readonly Cell[,] MyCells;
		internal Grouping MyRows, MyColumns, MySquares;
		internal GameBoard(int[,] startingBoard)
		{
			MyCells = new Cell[9, 9];
			MyRows = [];
			MyColumns = [];
			MySquares = [];
			for (int i = 0; i < 9; i++)
			{
				MyRows.Add(i, []);
				MyColumns.Add(i, []);
				MySquares.Add(i, []);
			}

			for (int row = 0; row < 9; row++)
			{
				for (int col = 0; col < 9; col++)
				{
					int square = Helper.GetSquare(row, col);
					Cell cell = new(startingBoard[row, col], row, col, MyRows[row], MyColumns[col], MySquares[square]);
					MyCells[row, col] = cell;
					MyRows[row].Add(cell);
					MyColumns[col].Add(cell);
					MySquares[square].Add(cell);
				}
			}
			MyRows.SetOptionsForGroup();
			MyColumns.SetOptionsForGroup();
			MySquares.SetOptionsForGroup();
		}

		internal void Print()
		{
			Console.WriteLine();
			for (int row = 0; row < 9; row++)
			{
				for (int col = 0; col < 9; col++)
				{
					Console.Write(MyCells[row, col].MyValue + " ");
					if (col % 3 == 2) Console.Write(" ");
				}
				Console.WriteLine();
				if (row % 3 == 2) Console.WriteLine();
			}
			Console.WriteLine();
		}

		internal int[,] CopyOfBoard()
		{
			int[,] boardCopy = new int[9, 9];
			for (int row = 0; row < 9; row++)
			{
				for (int col = 0; col < 9; col++)
				{
					boardCopy[row, col] = MyCells[row, col].MyValue;
				}
			}
			return boardCopy;
		}

		internal void SetOneValue(int row, int col, int value)
		{
			MyCells[row, col].MyValue = value;
		}
		internal bool CheckIfSolved()
		{
			Console.WriteLine("Checking if board is solved:");
			Print();

			// Check to make sure all cells have a value
			for (int row = 0; row < 9; row++)
			{
				for (int col = 0; col < 9; col++)
				{
					if (MyCells[row, col].MyValue == 0)
					{
						return false;
					}
				}
			}

			if (!MyRows.ValuesAreUnique()) return false;
			if (!MyColumns.ValuesAreUnique()) return false;
			if (!MySquares.ValuesAreUnique()) return false;
			return true;
		}
	}
	
	[Serializable]
	public class SolveImpossibleException : Exception
	{
	    public SolveImpossibleException ()
	    {}

	    public SolveImpossibleException (string message) 
	        : base(message)
	    {}

	    public SolveImpossibleException (string message, Exception innerException)
	        : base (message, innerException)
	    {}    
	}

	/*
	Testing
	Time to completion
	Total operations for each algorithm
	Re-order the priority on each algorithm
	Consider guessing on first square instead of first with two options
	*/
}
