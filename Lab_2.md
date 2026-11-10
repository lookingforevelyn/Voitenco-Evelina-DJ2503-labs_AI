The goal of this laboratory work is to implement a Tic-Tac-Toe (3×3) game in which the computer opponent never loses to a human player. To achieve this, the AI searches the entire game tree using the Minimax algorithm and always chooses an optimal move.
The minimax function :
static int Minimax(bool isMaximizing)
{
    if (CheckWin('O')) return 10;   
    if (CheckWin('X')) return -10;  
    if (IsDraw()) return 0;         

    if (isMaximizing)
    {
        int best = int.MinValue;
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                if (board[i, j] == '-')
                {
                    board[i, j] = 'O';
                    best = Math.Max(best, Minimax(false));
                    board[i, j] = '-';
                }
        return best;
    }
    else
    {
        int best = int.MaxValue;
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                if (board[i, j] == '-')
                {
                    board[i, j] = 'X';
                    best = Math.Min(best, Minimax(true));
                    board[i, j] = '-';
                }
        return best;
    }
}
The function first checks whether the position is terminal and returns the required score. Otherwise it tries every empty cell, makes the move, calls itself for the opponent, undoes the move (backtracking), and keeps the best value for the current player.
The full game tree of Tic-Tac-Toe contains 255,168 possible complete games and fewer than 600,000 distinct move sequences (nodes), so a complete search without any optimization finishes instantly on a modern computer. Since the computer moves second, it searches even smaller subtrees than the full tree from the empty board.
Because the AI chooses, at every turn, a move whose guaranteed outcome is the best possible, the human can at most reach a draw. This satisfies the requirement that the AI never loses.