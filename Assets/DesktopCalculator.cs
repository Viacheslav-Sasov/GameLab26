using System;
using System.Globalization;

// A simple, deterministic four-operation calculator (no expression evaluation).
internal sealed class DesktopCalculator
{
    private decimal stored, lastOperand;
    private string pending="", lastOperator="";
    private bool fresh=true;
    public string Display { get; private set; }="0";
    public void Press(string key)
    {
        if(key=="C"){stored=0;pending="";lastOperator="";fresh=true;Display="0";return;}
        if(Display=="Ошибка"){Press("C");if(key=="=")return;}
        if(key=="⌫"){if(!fresh)Display=Display.Length>1?Display.Substring(0,Display.Length-1):"0";if(Display=="-")Display="0";return;}
        if(key=="±"){if(Display!="0")Display=Display.StartsWith("-")?Display.Substring(1):"-"+Display;return;}
        if(key=="."||(key.Length==1&&char.IsDigit(key[0])))
        {
            if(fresh){Display="0";fresh=false;lastOperator="";}
            if(key=="."){if(!Display.Contains("."))Display+=".";return;}
            if(Display.Length<18)Display=Display=="0"?key:Display+key;
            return;
        }
        if(key!="="&&key!="+"&&key!="−"&&key!="×"&&key!="÷")return;
        if(!decimal.TryParse(Display,NumberStyles.Float,CultureInfo.InvariantCulture,out decimal number))return;
        try
        {
            if(key=="="&&pending==""&&fresh&&lastOperator!="")
            {
                stored=Apply(lastOperator,stored,lastOperand);
                Display=stored.ToString("G15",CultureInfo.InvariantCulture);
                return;
            }
            if(pending!=""&&!fresh)
            {
                if(key=="="){lastOperator=pending;lastOperand=number;}
                stored=Apply(pending,stored,number);
                Display=stored.ToString("G15",CultureInfo.InvariantCulture);
            }
            else if(pending=="")stored=number;
            if(key!="=")lastOperator="";
            pending=key=="="?"":key;fresh=true;
        }
        catch(ArithmeticException){Display="Ошибка";pending="";lastOperator="";fresh=true;}
    }
    private static decimal Apply(string op,decimal left,decimal right)
    {
        switch(op)
        {
            case "+":return left+right;
            case "−":return left-right;
            case "×":return left*right;
            case "÷":return left/right;
            default:return right;
        }
    }
}
