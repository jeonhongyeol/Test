using System;
using System.Globalization;
using System.Linq;
using UnityEngine;
namespace FirstShrine {
 [Serializable] public class Part { public string label,copy; }
 [Serializable] public class Reading {
  public string card_id,kind,title_ko,voice_script_ko,topic_id,topic_label,stem_ko,symbolic_ko,symbolic_hanja,term_ko,reading_mode;
  public string[] voice_lines_ko;
  public Part[] parts;
  public int ganzhi_index;
 }
 [Serializable] public class LunarMonth { public int year,month,days; public bool leap; public string start; }
 [Serializable] public class Archive { public Reading[] cards; public LunarMonth[] months; }
 public static class Almanac {
  static readonly DateTime Anchor=new DateTime(2026,12,16);
  public static DateTime Today { get { return DateTime.UtcNow.AddHours(9).Date; } }
  public static int Mod(int value,int modulo) { return (value%modulo+modulo)%modulo; }
  public static int Index(DateTime date) { return Mod((date.Date-Anchor).Days,60); }
  public static string Key(DateTime date) { return date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture); }
  public static bool Parse(string value,out DateTime date) {
   return DateTime.TryParseExact(value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date) && date.Year>=1900 && date.Year<=2050;
  }
  public static bool TryLunar(Archive archive,string value,bool leap,out DateTime solar) {
   solar=default(DateTime);
   if(value==null || value.Length!=10 || value[4]!='-' || value[7]!='-' ||
      !int.TryParse(value.Substring(0,4),out int y) || !int.TryParse(value.Substring(5,2),out int m) ||
      !int.TryParse(value.Substring(8,2),out int d)) return false;
   var row=archive.months.FirstOrDefault(a=>a.year==y&&a.month==m&&a.leap==leap);
   if(row==null||d<1||d>row.days||!Parse(row.start,out var first))return false;
   solar=first.AddDays(d-1); return true;
  }
  public static Reading Daily(Archive a,DateTime date,string topic,int choice){
   var all=a.cards.Where(c=>c.kind=="today_reading" && (string.IsNullOrEmpty(topic)||topic==c.topic_id)).ToArray();
   return all[Mod((date-Anchor).Days*3+choice,all.Length)];
  }
 }
}
