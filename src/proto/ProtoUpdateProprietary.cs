using System;
using System.Linq;
using GWconfig.cls;

namespace GWconfig.comm.proto;

public class ProtoUpdateProprietary : ProtoMessage, IProtoMessageReceivable, IProtoMessageSendable
{
	public const byte CommandAck = 1;

	public const byte CommandInit = 2;

	public const byte CommandData = 3;

	public const byte CommandFin = 4;

	public const byte AckErrorCRC = 251;

	public const byte AckErrorfileInfo = 252;

	public const byte AckErrorFlashWrite = 253;

	public const byte AckErrorSession = 254;

	public const byte AckError = byte.MaxValue;

	public const byte AckOK = 0;

	private int headerLength;

	public byte Command;

	public byte ConnectionID;

	public AckCode Ack;

	public FirmwareInfo FileInfo;

	public uint DataPosition;

	public byte[] Data;

	public ushort CRC { get; private set; }

	public ProtoUpdateProprietary(byte command = 0, byte connID = 0)
	{
		Header.Version = 49;
		Header.MessageType = ProtoMessagesType.Update;
		Command = command;
		ConnectionID = connID;
		headerLength = Header.Length + 2;
	}

	public ProtoUpdateProprietary(byte connID, AckCode ack)
		: this(1, connID)
	{
		Ack = ack;
	}

	public ProtoUpdateProprietary(byte connID, FirmwareInfo fileinfo)
		: this(2, connID)
	{
		FileInfo = fileinfo;
	}

	public ProtoUpdateProprietary(byte connID, uint dataPos, byte[] data)
		: this(3, connID)
	{
		DataPosition = dataPos;
		Data = data;
	}

	public ProtoUpdateProprietary(byte[] data)
		: this((byte)0, (byte)0)
	{
		Parse(data);
	}

	private void parseAck(byte[] data)
	{
		Ack = data[0];
	}

	private void parseInit(byte[] data)
	{
		FileInfo = new FirmwareInfo(data.Take(data.Length - 1).ToArray());
	}

	private void parseData(byte[] data)
	{
		if (BitConverter.IsLittleEndian)
		{
			Array.Reverse(data, 0, 2);
		}
		CRC = BitConverter.ToUInt16(data, 0);
		if (CRC != Crc16Modbus.ComputeChecksum(data.Take(data.Length - 1).Skip(2).ToArray()))
		{
			throw new CrcInvalidException();
		}
		if (BitConverter.IsLittleEndian)
		{
			Array.Reverse(data, 2, 4);
			Array.Reverse(data, 6, 2);
		}
		DataPosition = BitConverter.ToUInt32(data, 2);
		ushort num = BitConverter.ToUInt16(data, 6);
		Data = data.Take(data.Length - 1).Skip(8).ToArray();
		if (Data.Length != num)
		{
			throw new ArrayTypeMismatchException("Received data does not fit expected length");
		}
	}

	private void parseFin(byte[] data)
	{
	}

	public void Parse(byte[] data)
	{
		Header.Parse(data);
		if ((byte)Header.MessageType != (byte)ProtoMessagesType.Update)
		{
			throw new ArgumentException("Invalid message type");
		}
		if (Header.Version != 49)
		{
			throw new ArgumentException("Incompatible message type version");
		}
		Command = data[Header.Length];
		ConnectionID = data[Header.Length + 1];
		byte[] data2 = data.Skip(Header.Length + 2).ToArray();
		switch (Command)
		{
		case 1:
			parseAck(data2);
			break;
		case 2:
			parseInit(data2);
			break;
		case 3:
			parseData(data2);
			break;
		case 4:
			parseFin(data2);
			break;
		default:
			throw new ArgumentException("Invalid command");
		}
	}

	private byte[] getHeaderBytes()
	{
		byte[] array = new byte[headerLength];
		Header.MessageType = ProtoMessagesType.Update;
		Header.GetBytes().CopyTo(array, 0);
		array[Header.Length] = Command;
		array[Header.Length + 1] = ConnectionID;
		return array;
	}

	private byte[] getAckBytes()
	{
		byte[] array = new byte[headerLength + 2];
		getHeaderBytes().CopyTo(array, 0);
		array[headerLength] = Ack;
		array[headerLength + 1] = ProtoHeader.Tail;
		return array;
	}

	private byte[] getInitBytes()
	{
		byte[] array = new byte[headerLength + FileInfo.Length + 1];
		getHeaderBytes().CopyTo(array, 0);
		FileInfo.GetBytes().CopyTo(array, headerLength);
		array[headerLength + FileInfo.Length] = ProtoHeader.Tail;
		return array;
	}

	private byte[] getDataBytes()
	{
		byte[] array = new byte[headerLength + Data.Length + 9];
		ushort value = (ushort)Data.Length;
		getHeaderBytes().CopyTo(array, 0);
		BitConverter.GetBytes(DataPosition).CopyTo(array, headerLength + 2);
		BitConverter.GetBytes(value).CopyTo(array, headerLength + 6);
		Data.CopyTo(array, headerLength + 8);
		if (BitConverter.IsLittleEndian)
		{
			Array.Reverse(array, headerLength + 2, 4);
			Array.Reverse(array, headerLength + 6, 2);
		}
		Crc16Modbus.ComputeChecksumBytes(array.Take(array.Length - 1).Skip(headerLength + 2).ToArray()).CopyTo(array, headerLength);
		if (BitConverter.IsLittleEndian)
		{
			Array.Reverse(array, headerLength, 2);
		}
		array[headerLength + Data.Length + 8] = ProtoHeader.Tail;
		return array;
	}

	private byte[] getFinBytes()
	{
		byte[] array = new byte[headerLength + 1];
		getHeaderBytes().CopyTo(array, 0);
		array[headerLength] = ProtoHeader.Tail;
		return array;
	}

	public byte[] GetBytes()
	{
		return Command switch
		{
			1 => getAckBytes(), 
			2 => getInitBytes(), 
			3 => getDataBytes(), 
			4 => getFinBytes(), 
			_ => throw new ArgumentException("Invalid command"), 
		};
	}
}
