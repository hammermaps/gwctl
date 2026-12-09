namespace GWconfig.cls;

public class CCBoxItem
{
	private int val;

	private string name;

	public int Value
	{
		get
		{
			return val;
		}
		set
		{
			val = value;
		}
	}

	public string Name
	{
		get
		{
			return name;
		}
		set
		{
			name = value;
		}
	}

	public CCBoxItem()
	{
	}

	public CCBoxItem(string name, int val)
	{
		this.name = name;
		this.val = val;
	}

	public override string ToString()
	{
		return $"name: '{name}', value: {val}";
	}
}
