using UnityEngine;

public static class SaveSystem
{
    private const string BoardKey = "SavedBoard";
    private const string PlacingKey = "SavedPlacingPlayer";

    public static bool HasSave => PlayerPrefs.HasKey(BoardKey);

    public static void Save(int[] board, int placingPlayer)
    {
        PlayerPrefs.SetString(BoardKey, string.Join(",", board));
        PlayerPrefs.SetInt(PlacingKey, placingPlayer);
        PlayerPrefs.Save();
    }

    public static bool TryLoad(int[] board, out int placingPlayer)
    {
        placingPlayer = 0;

        if (!HasSave)
            return false;

        string[] cells = PlayerPrefs.GetString(BoardKey).Split(',');
        if (cells.Length != board.Length)
            return false;

        for (int i = 0; i < board.Length; i++)
        {
            if (!int.TryParse(cells[i], out board[i]))
                return false;
        }

        placingPlayer = PlayerPrefs.GetInt(PlacingKey, 0);
        return true;
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(BoardKey);
        PlayerPrefs.DeleteKey(PlacingKey);
        PlayerPrefs.Save();
    }
}