/*
THATS THE GAME I WROTE FOR A C# LAB, ITS A SIMPLE GAME, LATER I ADDED A MINIMAX ALGORITHM.
 
using System;

class TicTacToe
{
    static char[,] board = new char[3, 3];
    static int playerScore = 0;
    static int compScore = 0;
    static Random rand = new Random();

    static void Main()
    {
        GameLoop();
    }

    
    static void GameLoop()
    {
        while (true)
        {
            SetupGame();
            PlayGame();
            ShowScore();

            if (!PlayAgain())
                break;
        }
    }

    static void SetupGame()
    {
        InitBoard();
    }

    
    static void PlayGame()
    {
        while (true)
        {
            DrawBoard();

            PlayerTurn();
            if (CheckGameEnd('X', "You won!", ref playerScore))
                return;

            ComputerTurn();
            if (CheckGameEnd('O', "Computer won!", ref compScore))
                return;
        }
    }

    
    static void PlayerTurn()
    {
        while (true)
        {
            Console.WriteLine("Introduce row and column (0-2 0-2):");

            int r = int.Parse(Console.ReadLine());
            int c = int.Parse(Console.ReadLine());

            if (IsValidMove(r, c))
            {
                board[r, c] = 'X';
                break;
            }
            else
            {
                Console.WriteLine("Invalid move, try again.");
            }
        }
    }

    static void ComputerTurn()
    {
        if (TryMove('O')) return; // win
        if (TryMove('X')) return; // block

        MakeRandomMove();
    }

    static void MakeRandomMove()
    {
        while (true)
        {
            int r = rand.Next(0, 3);
            int c = rand.Next(0, 3);

            if (board[r, c] == '-')
            {
                board[r, c] = 'O';
                break;
            }
        }
    }

    
    static bool CheckGameEnd(char symbol, string message, ref int score)
    {
        if (CheckWin(symbol))
        {
            DrawBoard();
            Console.WriteLine(message);
            score++;
            return true;
        }

        if (IsDraw())
        {
            DrawBoard();
            Console.WriteLine("Draw!");
            return true;
        }

        return false;
    }

    static bool TryMove(char symbol)
    {
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                if (board[i, j] == '-')
                {
                    board[i, j] = symbol;

                    if (CheckWin(symbol))
                    {
                        board[i, j] = 'O';
                        return true;
                    }

                    board[i, j] = '-';
                }
            }
        }
        return false;
    }

    static bool CheckWin(char s)
    {
        for (int i = 0; i < 3; i++)
        {
            if ((board[i, 0] == s && board[i, 1] == s && board[i, 2] == s) ||
                (board[0, i] == s && board[1, i] == s && board[2, i] == s))
                return true;
        }

        return (board[0, 0] == s && board[1, 1] == s && board[2, 2] == s) ||
               (board[0, 2] == s && board[1, 1] == s && board[2, 0] == s);
    }

    static bool IsDraw()
    {
        foreach (char c in board)
            if (c == '-') return false;

        return true;
    }

    static bool IsValidMove(int r, int c)
    {
        return r >= 0 && r < 3 &&
               c >= 0 && c < 3 &&
               board[r, c] == '-';
    }

    
    static void DrawBoard()
    {
        Console.WriteLine();

        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 3; j++)
                Console.Write(board[i, j] + " ");

            Console.WriteLine();
        }

        Console.WriteLine();
    }

    static void ShowScore()
    {
        Console.WriteLine($"Score: Player {playerScore} - Computer {compScore}");
    }

    static bool PlayAgain()
    {
        Console.WriteLine("Mai jucam? (y/n)");
        return Console.ReadLine().ToLower() == "y";
    }

    
    static void InitBoard()
    {
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                board[i, j] = '-';
    }
}*/

class TicTacToe
{
    static char[,] board = new char[3, 3];
    static int playerScore = 0;
    static int compScore = 0;

    static void Main()
    {
        GameLoop();
    }

    static void GameLoop()
    {
        while (true)
        {
            SetupGame();
            PlayGame();
            ShowScore();

            if (!PlayAgain())
                break;
        }
    }

    static void SetupGame()
    {
        InitBoard();
    }

    static void PlayGame()
    {
        while (true)
        {
            DrawBoard();

            PlayerTurn();
            if (CheckGameEnd('X', "You won!", ref playerScore))
                return;

            ComputerTurn();
            if (CheckGameEnd('O', "Computer won!", ref compScore))
                return;
        }
    }

    static void PlayerTurn()
    {
        while (true)
        {
            Console.WriteLine("Introduce row and column (0-2 0-2):");

            string[] parts = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 2 &&
                int.TryParse(parts[0], out int r) &&
                int.TryParse(parts[1], out int c) &&
                IsValidMove(r, c))
            {
                board[r, c] = 'X';
                break;
            }

            Console.WriteLine("Invalid move, try again.");
        }
    }

    static void ComputerTurn()
    {
        int bestScore = int.MinValue;
        int bestRow = -1;
        int bestCol = -1;

        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                if (board[i, j] == '-')
                {
                    board[i, j] = 'O';                 
                    int score = Minimax(false);        
                    board[i, j] = '-';                 

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestRow = i;
                        bestCol = j;
                    }
                }
            }
        }

        board[bestRow, bestCol] = 'O';
    }

    static int Minimax(bool isMaximizing)
    {
        if (CheckWin('O')) return 10;   
        if (CheckWin('X')) return -10; 
        if (IsDraw()) return 0;         

        if (isMaximizing)
        {
            int best = int.MinValue;

            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    if (board[i, j] == '-')
                    {
                        board[i, j] = 'O';
                        best = Math.Max(best, Minimax(false));
                        board[i, j] = '-';
                    }
                }
            }
            return best;
        }
        else
        {
            int best = int.MaxValue;

            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    if (board[i, j] == '-')
                    {
                        board[i, j] = 'X';
                        best = Math.Min(best, Minimax(true));
                        board[i, j] = '-';
                    }
                }
            }
            return best;
        }
    }


    static bool CheckGameEnd(char symbol, string message, ref int score)
    {
        if (CheckWin(symbol))
        {
            DrawBoard();
            Console.WriteLine(message);
            score++;
            return true;
        }

        if (IsDraw())
        {
            DrawBoard();
            Console.WriteLine("Draw!");
            return true;
        }

        return false;
    }

    static bool CheckWin(char s)
    {
        for (int i = 0; i < 3; i++)
        {
            if ((board[i, 0] == s && board[i, 1] == s && board[i, 2] == s) ||
                (board[0, i] == s && board[1, i] == s && board[2, i] == s))
                return true;
        }

        return (board[0, 0] == s && board[1, 1] == s && board[2, 2] == s) ||
               (board[0, 2] == s && board[1, 1] == s && board[2, 0] == s);
    }

    static bool IsDraw()
    {
        foreach (char c in board)
            if (c == '-') return false;

        return true;
    }

    static bool IsValidMove(int r, int c)
    {
        return r >= 0 && r < 3 &&
               c >= 0 && c < 3 &&
               board[r, c] == '-';
    }

    static void DrawBoard()
    {
        Console.WriteLine();

        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 3; j++)
                Console.Write(board[i, j] + " ");

            Console.WriteLine();
        }

        Console.WriteLine();
    }

    static void ShowScore()
    {
        Console.WriteLine($"Score: Player {playerScore} - Computer {compScore}");
    }

    static bool PlayAgain()
    {
        Console.WriteLine("Do you want to play again? (y/n)");
        return Console.ReadLine().ToLower() == "y";
    }

    static void InitBoard()
    {
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                board[i, j] = '-';
    }
}