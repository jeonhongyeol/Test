using System;
using System.Globalization;
using System.Linq;
using UnityEngine;
namespace FirstShrine {
 [Serializable] public class Part { public string label,copy; }
 [Serializable] public class Reading {
  public string card_id,kind,title_ko,voice_script_ko,topic_id,topic_label,stem_ko,symbolic_ko,symbolic_hanja,term_ko,reading_mode;
  public string branch_ko,stem_element_ko,branch_element_ko;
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
  static readonly string[] StemImages={
   "곧게 자라는 나무", "유연하게 뻗는 풀과 덩굴", "사방을 밝히는 햇빛", "가까운 곳을 비추는 등불",
   "넓게 펼쳐진 땅", "기르고 보살피는 밭", "단단하게 벼리는 쇠", "정교하게 다듬은 금속",
   "넓게 흐르는 물", "스며들어 기르는 빗물"
  };
  static readonly string[] BranchSeasons={
   "한겨울", "겨울의 끝", "봄의 시작", "한봄", "봄의 끝", "여름의 시작",
   "한여름", "여름의 끝", "가을의 시작", "한가을", "가을의 끝", "겨울의 시작"
  };
  static readonly string[] Elements={"목","화","토","금","수"};

  public static string DescribeDayPillar(Reading reading){
   var image=StemImages[reading.ganzhi_index%StemImages.Length];
   var season=BranchSeasons[reading.ganzhi_index%BranchSeasons.Length];
   var stem=Array.IndexOf(Elements,reading.stem_element_ko);
   var branch=Array.IndexOf(Elements,reading.branch_element_ko);
   string meaning;
   if(stem==branch)meaning="천간과 지지가 같은 오행을 공유해요.";
   else if((branch+1)%Elements.Length==stem)meaning="오행의 상생에서 지지가 일간을 돕는 관계예요.";
   else if((stem+1)%Elements.Length==branch)meaning="오행의 상생에서 일간이 지지를 돕는 관계예요.";
   else if((stem+2)%Elements.Length==branch)meaning="오행의 상극에서 일간이 지지의 기운을 조절하는 관계예요.";
   else meaning="오행의 상극에서 지지가 일간의 기운을 조절하는 관계예요.";
   return $"전통 명리에서 {reading.stem_ko} 일간은 {image}에 비유하고, {reading.branch_ko} 지지는 {season}에 대응시켜요. {meaning} 이 해석은 태어난 날의 두 글자를 기준으로 해요.";
  }

  public static Reading Daily(Archive a,DateTime date,string topic,int choice){
   var all=a.cards.Where(c=>c.kind=="today_reading" && (string.IsNullOrEmpty(topic)||topic==c.topic_id)).ToArray();
   return all[Mod((date-Anchor).Days*3+choice,all.Length)];
  }
 }
}
