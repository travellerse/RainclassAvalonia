using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RainclassAvalonia.Core.Models;

/// <summary>
/// 表示雨课堂用户信息
/// </summary>
public class User
{
    [JsonPropertyName("id")]
    public string UserId { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("school_number")]
    public string SchoolNumber { get; set; } = string.Empty;

    public override bool Equals(object? obj)
    {
        return obj is User user && UserId == user.UserId;
    }

    public override int GetHashCode()
    {
        return UserId.GetHashCode();
    }
}

/// <summary>
/// 表示课程信息
/// </summary>
public class LessonInfo
{
    [JsonPropertyName("lessonId")]
    public string LessonId { get; set; } = string.Empty;

    [JsonPropertyName("courseName")]
    public string CourseName { get; set; } = string.Empty;

    [JsonPropertyName("classroomId")]
    public string ClassroomId { get; set; } = string.Empty;
}

/// <summary>
/// 表示详细的课程基本信息
/// </summary>
public class LessonBasicInfo
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("startTime")]
    public long StartTime { get; set; }

    [JsonPropertyName("teacher")]
    public TeacherInfo Teacher { get; set; } = new();
}

/// <summary>
/// 教师信息
/// </summary>
public class TeacherInfo
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// 表示课程题目
/// </summary>
public class Problem
{
    [JsonPropertyName("problemId")]
    public string ProblemId { get; set; } = string.Empty;

    [JsonPropertyName("problemType")]
    public int ProblemType { get; set; }

    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("answers")]
    public List<string> Answers { get; set; } = new();

    [JsonPropertyName("blanks")]
    public List<BlankInfo>? Blanks { get; set; }

    [JsonPropertyName("result")]
    public object? Result { get; set; }
}

/// <summary>
/// 填空题信息
/// </summary>
public class BlankInfo
{
    [JsonPropertyName("answers")]
    public List<string> Answers { get; set; } = new();
}

/// <summary>
/// 表示一个课程实例的运行时状态
/// </summary>
public class Lesson
{
    public string LessonId { get; set; } = string.Empty;
    public string LessonName { get; set; } = string.Empty;
    public string ClassroomId { get; set; } = string.Empty;
    
    public string Title { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public long StartTime { get; set; }

    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;

    // 运行时状态
    public Dictionary<string, int> ReceiveDanmu { get; set; } = new();
    public Dictionary<string, double> SentDanmuDict { get; set; } = new();
    public Dictionary<string, List<double>> DanmuDict { get; set; } = new();
    
    public List<Problem> Problems { get; set; } = new();
    public Dictionary<int, List<string>> ProblemsDict { get; set; } = new();
    public List<string> UnlockedProblems { get; set; } = new();
    
    public List<User> Classmates { get; set; } = new();
    
    public override bool Equals(object? obj)
    {
        return obj is Lesson lesson && LessonId == lesson.LessonId;
    }

    public override int GetHashCode()
    {
        return LessonId.GetHashCode();
    }
}
