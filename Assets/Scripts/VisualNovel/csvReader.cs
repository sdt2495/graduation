using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// CSV読み込み君
/// </summary>
public class CSVReader : MonoBehaviour
{
    private List<string[]> csvData = new List<string[]>(); // CSVファイルの中身(string)を入れるリスト




    #region CSVを読み込む

    /// <summary>
    /// CSVを読み込む
    /// </summary>
    public void LoadCSV(string csvName)
    {
        // 前回読み込んだCSVを削除
        csvData.Clear();

        // CSV読み込み
        TextAsset csv = Resources.Load<TextAsset>("csv/" + csvName);
        if (csv == null)
        {
            Debug.LogError($"CSVが見つかりません : {csvName}");
            return;
        }

        // CSV全体を取得
        string csvText = csv.text;

        // UTF-8 BOMを削除
        csvText = csvText.TrimStart('\uFEFF');

        // CSV全体を解析
        ParseCSV(csvText);
    }
    #endregion


    #region 取得
    /// <summary>
    /// 全行数を取得
    /// </summary>
    public int GetCount()
    {
        return csvData.Count;
    }

    /// <summary>
    /// i行目を返す
    /// </summary>
    public string[] GetLine(int index)
    {
        return csvData[index];
    }
    #endregion


    #region CSVを解析する

    /// <summary>
    /// CSVを解析する
    /// ダブルクォーテーション内のカンマ・改行にも対応
    /// </summary>
    private void ParseCSV(string text)
    {
        List<string> row = new List<string>();
        StringBuilder field = new StringBuilder();

        bool inQuotes = false;
        bool rowStarted = false;

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];

            // ダブルクォーテーション
            if (c == '"')
            {
                if (inQuotes)
                {
                    //「""」は「"」として扱う
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else if (field.Length == 0)
                {
                    inQuotes = true;
                }
                else
                {
                    field.Append(c);
                }

                rowStarted = true;
                continue;
            }

            // クォーテーション内
            if (inQuotes)
            {
                // 改行をセリフ内の改行として扱う
                if (c == '\r')
                {
                    if (i + 1 < text.Length && text[i + 1] == '\n')
                    {
                        i++;
                    }
                    field.Append('\n');
                }
                else
                {
                    field.Append(c);
                }

                continue;
            }

            // セルの区切り
            if (c == ',')
            {
                row.Add(field.ToString());
                field.Clear();

                rowStarted = true;
            }
            // 行の区切り
            else if (c == '\r' || c == '\n')
            {
                row.Add(field.ToString());
                field.Clear();

                // CRLFの場合は2文字分読み飛ばす
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }

                if (rowStarted || row.Count > 1 || row[0].Length > 0)
                {
                    csvData.Add(row.ToArray());
                }

                row.Clear();
                rowStarted = false;
            }
            else
            {
                field.Append(c);
                rowStarted = true;
            }
        }

        // 最後の行を追加
        if (rowStarted || row.Count > 0 || field.Length > 0)
        {
            row.Add(field.ToString());
            csvData.Add(row.ToArray());
        }

        // クォーテーションの閉じ忘れ
        if (inQuotes)
        {
            Debug.LogWarning("CSVのダブルクォーテーションが閉じられていません。");
        }
    }
    #endregion
}