using System;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public enum GamePhase { Placement, Movement, Flying }
    public GamePhase currentPhase = GamePhase.Placement;

    [SerializeField] GameObject piecePrefab;
    [SerializeField] Transform[] boardPositions;
    [SerializeField] UIManager uiManager;
    [SerializeField] AudioManager audioManager;

    private int _currentPlayer = 0;
    private int[] _piecesToPlace = { 9, 9 };
    private bool _isRemoving = false;
    private GameObject _selectedPiece = null;
    private string[] _playerName = new string[2];
    private Color[] _playerColor = new Color[2];

    public event EventHandler<WinEvent> OnGameWon;

    private void Awake()
    {
        if (audioManager == null)
            audioManager = AudioManager.Instance ?? FindFirstObjectByType<AudioManager>();
        if (uiManager == null)
            uiManager = FindFirstObjectByType<UIManager>();
    }

    void Start()
    {
        _playerName[0] = "Player 1";
        _playerName[1] = "Player 2";
        _playerColor[0] = Color.white;
        _playerColor[1] = Color.red;

        uiManager.UpdateTurnText(_playerName[_currentPlayer], _playerColor[_currentPlayer]);

        OnGameWon += uiManager.OnGameEnd;
    }

    public void TryPlacePiece(int positionIndex)
    {
        BoardPosition position = boardPositions[positionIndex].GetComponent<BoardPosition>();
        if (position.IsOccupied || currentPhase != GamePhase.Placement) return;

        GameObject piece = Instantiate(piecePrefab, boardPositions[positionIndex].position, Quaternion.identity);
        piece.GetComponent<Piece>().SetOwner(_currentPlayer);
        position.SetPiece(piece);

        _piecesToPlace[_currentPlayer]--;

        if (CheckForMill(positionIndex, _currentPlayer))
        {
            _isRemoving = true;
            uiManager.UpdateInstruction("Remove an opponent's piece");
            HighlightRemovablePieces();
        }
        else
        {
            SwitchTurnOrNextPhase();
        }
    }

    void SwitchTurnOrNextPhase()
    {
        if (currentPhase == GamePhase.Placement)
        {
            if (_piecesToPlace[0] == 0 && _piecesToPlace[1] == 0)
                currentPhase = GamePhase.Movement;

            _currentPlayer = 1 - _currentPlayer;
        }
        else
        {
            _currentPlayer = 1 - _currentPlayer;
        }

        if (CountPlayerPieces(_currentPlayer) == 3 && currentPhase != GamePhase.Placement)
            currentPhase = GamePhase.Flying;
        else if (currentPhase != GamePhase.Placement)
            currentPhase = GamePhase.Movement;

        if (IsGameOver())
        {
            int winner = 1 - _currentPlayer;
            OnGameWon?.Invoke(this, new WinEvent(winner));
            return;
        }

        uiManager.UpdateTurnText(_playerName[_currentPlayer], _playerColor[_currentPlayer]);
        int piecesLeft = _piecesToPlace[_currentPlayer];
        uiManager.UpdateInstruction(
            currentPhase == GamePhase.Placement ? $"Place a piece, {piecesLeft} left" :
            currentPhase == GamePhase.Movement ? "Move a piece" :
            "Fly piece to any position");
    }

    private bool CheckForMill(int positionIndex, int player)
    {
        foreach (var mill in mills)
        {
            if (Array.IndexOf(mill, positionIndex) >= 0)
            {
                bool isMill = true;
                foreach (var posIndex in mill)
                {
                    var pos = boardPositions[posIndex].GetComponent<BoardPosition>();
                    if (pos.GetPiece() == null || pos.GetPiece().GetComponent<Piece>().GetOwner() != player)
                    {
                        isMill = false;
                        break;
                    }
                }
                if (isMill) return true;
            }
        }
        return false;
    }

    public void HandleMovementClick(int positionIndex)
    {
        var pos = boardPositions[positionIndex].GetComponent<BoardPosition>();

        if (_selectedPiece == null)
        {
            if (pos.GetPiece() != null && pos.GetPiece().GetComponent<Piece>().GetOwner() == _currentPlayer)
            {
                _selectedPiece = pos.GetPiece();
                _selectedPiece.GetComponent<Piece>().SetHighlight(true);

                int fromIndex = pos.GetIndex();
                for (int i = 0; i < boardPositions.Length; i++)
                {
                    var bp = boardPositions[i].GetComponent<BoardPosition>();
                    bool canHighlight = currentPhase == GamePhase.Flying ? !bp.IsOccupied :
                        Array.IndexOf(availableMoves[fromIndex], i) >= 0 && !bp.IsOccupied;

                    if (canHighlight)
                        bp.SetHighlight(Color.green, true);
                }
            }
        }
        else
        {
            int fromIndex = FindPieceIndex(_selectedPiece);
            bool canMove = currentPhase == GamePhase.Flying ? !pos.IsOccupied :
                Array.IndexOf(availableMoves[fromIndex], positionIndex) >= 0 && !pos.IsOccupied;

            if (canMove)
            {
                boardPositions[fromIndex].GetComponent<BoardPosition>().SetPiece(null);
                _selectedPiece.transform.position = pos.transform.position;
                pos.SetPiece(_selectedPiece);

                if (CheckForMill(positionIndex, _currentPlayer))
                {
                    _isRemoving = true;
                    uiManager.UpdateInstruction("Remove an opponent's piece");
                    ClearAllHighlights();
                    HighlightRemovablePieces();
                }
                else
                {
                    SwitchTurnOrNextPhase();
                    ClearAllHighlights();
                }

                _selectedPiece.GetComponent<Piece>().SetHighlight(false);
                _selectedPiece = null;
            }
            else
            {
                _selectedPiece.GetComponent<Piece>().SetHighlight(false);
                _selectedPiece = null;
                ClearAllHighlights();
            }
        }
    }

    public void FinishRemove()
    {
        _isRemoving = false;
        ClearAllHighlights();
        SwitchTurnOrNextPhase();
    }

    private int FindPieceIndex(GameObject piece)
    {
        for (int i = 0; i < boardPositions.Length; i++)
            if (boardPositions[i].GetComponent<BoardPosition>().GetPiece() == piece)
                return i;

        return -1;
    }

    public bool IsPartOfMill(int index)
    {
        int owner = boardPositions[index].GetComponent<BoardPosition>().GetPiece().GetComponent<Piece>().GetOwner();

        foreach (var mill in mills)
        {
            if (Array.IndexOf(mill, index) >= 0)
            {
                bool fullMill = true;
                foreach (var pos in mill)
                {
                    var bp = boardPositions[pos].GetComponent<BoardPosition>();
                    if (bp.GetPiece() == null || bp.GetPiece().GetComponent<Piece>().GetOwner() != owner)
                    {
                        fullMill = false;
                        break;
                    }
                }
                if (fullMill) return true;
            }
        }
        return false;
    }

    public bool AllOpponentPiecesInMills()
    {
        int opponent = 1 - _currentPlayer;
        foreach (var pos in boardPositions)
        {
            var bp = pos.GetComponent<BoardPosition>();
            if (bp.GetPiece() != null)
            {
                Piece piece = bp.GetPiece().GetComponent<Piece>();
                if (piece.GetOwner() == opponent && !IsPartOfMill(bp.GetIndex()))
                    return false;
            }
        }
        return true;
    }

    private int CountPlayerPieces(int player)
    {
        int count = 0;
        foreach (var pos in boardPositions)
        {
            var bp = pos.GetComponent<BoardPosition>();
            if (bp.GetPiece() != null && bp.GetPiece().GetComponent<Piece>().GetOwner() == player)
                count++;
        }
        return count;
    }

    private bool IsGameOver()
    {
        if (currentPhase == GamePhase.Placement)
            return false;

        int pieces = CountPlayerPieces(_currentPlayer);
        if (pieces < 3)
            return true;

        if (currentPhase == GamePhase.Flying)
            return false;

        foreach (var pos in boardPositions)
        {
            var bp = pos.GetComponent<BoardPosition>();
            if (bp.GetPiece() != null && bp.GetPiece().GetComponent<Piece>().GetOwner() == _currentPlayer)
            {
                int from = bp.GetIndex();
                foreach (int to in availableMoves[from])
                    if (!boardPositions[to].GetComponent<BoardPosition>().IsOccupied)
                        return false;
            }
        }
        return true;
    }

    public void ClearAllHighlights()
    {
        foreach (var bp in boardPositions)
            bp.GetComponent<BoardPosition>().SetHighlight(Color.clear, false);
    }

    public void HighlightRemovablePieces()
    {
        int opponent = 1 - _currentPlayer;
        bool allInMills = AllOpponentPiecesInMills();

        foreach (var bps in boardPositions)
        {
            var bp = bps.GetComponent<BoardPosition>();
            if (bp.GetPiece() != null)
            {
                Piece piece = bp.GetPiece().GetComponent<Piece>();
                if (piece.GetOwner() == opponent)
                {
                    if (!IsPartOfMill(bp.GetIndex()) || allInMills)
                        bp.SetHighlight(Color.green, true);
                }
            }
        }
    }

    public int GetCurrentPlayer() => _currentPlayer;
    public GamePhase GetCurrentPhase() => currentPhase;
    public bool IsRemoving() => _isRemoving;
    public bool IsGameOverFlag() => uiManager.IsGameOverFlag();

    private int[][] mills = new int[][]
    {
        new int[] {0, 1, 2}, new int[] {3, 4, 5}, new int[] {6, 7, 8},
        new int[] {9, 10, 11}, new int[] {12, 13, 14}, new int[] {15, 16, 17},
        new int[] {18, 19, 20}, new int[] {21, 22, 23},
        new int[] {0, 9, 21}, new int[] {3, 10, 18}, new int[] {6, 11, 15},
        new int[] {1, 4, 7}, new int[] {16, 19, 22}, new int[] {8, 12, 17},
        new int[] {5, 13, 20}, new int[] {2, 14, 23}
    };

    private Dictionary<int, int[]> availableMoves = new Dictionary<int, int[]>
    {
        {0, new[] {1,9}}, {1, new[] {0,2,4}}, {2, new[] {1,14}},
        {3, new[] {4,10}}, {4, new[] {1,3,5,7}}, {5, new[] {4,13}},
        {6, new[] {7,11}}, {7, new[] {4,6,8}}, {8, new[] {7,12}},
        {9, new[] {0,10,21}}, {10, new[] {3,9,11,18}}, {11, new[] {6,10,15}},
        {12, new[] {8,13,17}}, {13, new[] {5,12,14,20}}, {14, new[] {2,13,23}},
        {15, new[] {11,16}}, {16, new[] {15,17,19}}, {17, new[] {12,16}},
        {18, new[] {10,19}}, {19, new[] {16,18,20,22}}, {20, new[] {13,19}},
        {21, new[] {9,22}}, {22, new[] {19,21,23}}, {23, new[] {14,22}}
    };
}
