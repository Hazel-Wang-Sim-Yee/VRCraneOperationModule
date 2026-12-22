/*
    This script handles the saving and adding of data entries into an excel file
    Tutorial used: https://www.youtube.com/watch?v=sU_Y2g1Nidk
    Edited by: Claude
*/

using UnityEngine;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System;
using TMPro;

public class CSVWriter : MonoBehaviour
{
    [System.Serializable]
    public class Player
    {
        public string employeeId;
        public string employeeName;
        public string currentTime;
        public float time;
        public float collisions;
        public float signalAccuracy;
        public float travelAccuracy;
    }

    [System.Serializable]
    public class PlayerList
    {
        public List<Player> player;
    }

    public PlayerList allPlayersData = new PlayerList();

    public static CSVWriter Instance {get; private set;}

    // TEST
    [Header("TESTING")]
    [SerializeField] TextMeshProUGUI dataSaveText;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // TEST
        //AddEntry("0123", "TestEmployee", 10, 1, 1, 90);
    }

    /// <summary>
    /// Create/append an excel file with entries.
    /// </summary>
    public void WriteCSV()
    {
        if (allPlayersData.player.Count == 0) return;
        
        string path = GetSavePath();
        bool exists = File.Exists(path);

        using (var tw = new StreamWriter(path, true))   // true = append
        {
            // Check if the file with the same name exists. If it is, don't add another header
            if (!exists) tw.WriteLine("Employee Id,Employee Name,Time Completed,Duration,Collisions Made,Incorrect Travel Direction,Travel Accuracy");
            
            string Csv(string s) => $"\"{s.Replace("\"", "\"\"")}\"";
            string CsvText(string s) => $"=\"{s}\"";
            
            // Append all the player data
            foreach (Player p in allPlayersData.player)
            {
                TimeSpan time = TimeSpan.FromSeconds(p.time);
                tw.WriteLine($"{CsvText(p.employeeId)},{Csv(p.employeeName)},{p.currentTime},{time.Minutes:00}:{time.Seconds:00},{p.collisions},{p.signalAccuracy},{p.travelAccuracy}%");
            }
        }

        allPlayersData.player.Clear(); //Remove all entries already added into the excel

        // TEST (see where the file saved to)
        // dataSaveText.text = $"saved to: {path}";
    }

    /// <summary>
    /// Add to the allPlayersData list to be saved
    /// </summary>
    /// <param name="time"></param>
    /// <param name="collisions"></param>
    /// <param name="signalAccuracy"></param>
    /// <param name="travelAccuracy"></param>
    public void AddEntry(string id, string name, float time, float collisions, float signalAccuracy, float travelAccuracy)
    {
        allPlayersData.player.Add(new Player
        {
            employeeId = id,
            employeeName = name,
            currentTime = $"{System.DateTime.Now:HH:mm:ss}",
            time = time,
            collisions = collisions,
            signalAccuracy = signalAccuracy,
            travelAccuracy = travelAccuracy
        });
        WriteCSV();
    }

    /// <summary>
    /// Return the file path based on status
    /// </summary>
    /// <returns></returns>
    string GetSavePath()
    {
    #if UNITY_ANDROID && !UNITY_EDITOR
        return Path.Combine(Application.persistentDataPath, $"CraneOp_{System.DateTime.Now:yyyyMMdd}.csv");
    #else
        string downloads = Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
            "Downloads");
        return Path.Combine(downloads, $"CraneOp_{System.DateTime.Now:yyyyMMdd}.csv");
    #endif
    }
}
