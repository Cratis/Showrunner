// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;

namespace Cratis.Showrunner.WatchdogJob.ImageRetention;

/// <summary>
/// The few messages of the container runtime interface the job speaks, written and read by hand. The job is compiled natively and calls two methods of one
/// service, so a protocol buffers library and its generated code would weigh more than everything else in the program.
/// </summary>
/// <remarks>
/// The field numbers are those of <c>k8s.io/cri-api/pkg/apis/runtime/v1/api.proto</c>: <c>ListImagesResponse.images = 1</c>, <c>Image.id = 1</c>,
/// <c>Image.repo_tags = 2</c>, <c>Image.repo_digests = 3</c>, <c>Image.size = 4</c>, <c>RemoveImageRequest.image = 1</c>, <c>ImageSpec.image = 1</c>.
/// </remarks>
public static class Protobuf
{
    /// <summary>
    /// Wraps a message in the framing of a gRPC call: a flag byte for no compression, then the length in four bytes.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <returns>The frame.</returns>
    public static byte[] Frame(ReadOnlySpan<byte> message)
    {
        var frame = new byte[5 + message.Length];
        BinaryPrimitives.WriteUInt32BigEndian(frame.AsSpan(1, 4), (uint)message.Length);
        message.CopyTo(frame.AsSpan(5));
        return frame;
    }

    /// <summary>
    /// Takes the message out of a gRPC frame.
    /// </summary>
    /// <param name="frame">The bytes of the response body.</param>
    /// <returns>The message, empty when the body holds none.</returns>
    /// <exception cref="InvalidDataException">The frame is compressed, or shorter than it says.</exception>
    public static ReadOnlyMemory<byte> Unframe(ReadOnlyMemory<byte> frame)
    {
        if (frame.Length == 0)
        {
            return ReadOnlyMemory<byte>.Empty;
        }

        if (frame.Length < 5 || frame.Span[0] != 0)
        {
            throw new InvalidDataException("the response is compressed or is not a gRPC frame");
        }

        var length = (int)BinaryPrimitives.ReadUInt32BigEndian(frame.Span.Slice(1, 4));
        if (frame.Length < 5 + length)
        {
            throw new InvalidDataException("the response ends before its message does");
        }

        return frame.Slice(5, length);
    }

    /// <summary>
    /// Writes a <c>RemoveImageRequest</c>.
    /// </summary>
    /// <param name="image">The image to remove: an id, a tag or a digest reference.</param>
    /// <returns>The message.</returns>
    public static byte[] RemoveImageRequest(string image)
    {
        var spec = LengthDelimited(1, Encoding.UTF8.GetBytes(image));
        return LengthDelimited(1, spec);
    }

    /// <summary>
    /// Reads a <c>ListImagesResponse</c>.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <returns>The images.</returns>
    /// <exception cref="InvalidDataException">The message is malformed.</exception>
    public static IReadOnlyList<NodeImage> ListImagesResponse(ReadOnlyMemory<byte> message)
    {
        var images = new List<NodeImage>();
        foreach (var (field, wire, value, _) in Fields(message))
        {
            if (field == 1 && wire == 2)
            {
                images.Add(Image(value));
            }
        }

        return images;
    }

    static NodeImage Image(ReadOnlyMemory<byte> message)
    {
        var id = string.Empty;
        var tags = new List<string>();
        var digests = new List<string>();
        long size = 0;
        foreach (var (field, wire, value, number) in Fields(message))
        {
            switch (field, wire)
            {
                case (1, 2):
                    id = Encoding.UTF8.GetString(value.Span);
                    break;
                case (2, 2):
                    tags.Add(Encoding.UTF8.GetString(value.Span));
                    break;
                case (3, 2):
                    digests.Add(Encoding.UTF8.GetString(value.Span));
                    break;
                case (4, 0):
                    size = (long)number;
                    break;
            }
        }

        return new NodeImage(id, tags, digests, size);
    }

    static byte[] LengthDelimited(int field, byte[] bytes)
    {
        var tag = Varint((ulong)((field << 3) | 2));
        var length = Varint((ulong)bytes.Length);
        var result = new byte[tag.Length + length.Length + bytes.Length];
        tag.CopyTo(result, 0);
        length.CopyTo(result, tag.Length);
        bytes.CopyTo(result, tag.Length + length.Length);
        return result;
    }

    static byte[] Varint(ulong value)
    {
        var bytes = new List<byte>();
        while (value >= 0x80)
        {
            bytes.Add((byte)(value | 0x80));
            value >>= 7;
        }

        bytes.Add((byte)value);
        return [.. bytes];
    }

    static List<(int Field, int Wire, ReadOnlyMemory<byte> Value, ulong Number)> Fields(ReadOnlyMemory<byte> message)
    {
        var position = 0;
        var result = new List<(int, int, ReadOnlyMemory<byte>, ulong)>();
        while (position < message.Length)
        {
            var key = ReadVarint(message.Span, ref position);
            var field = (int)(key >> 3);
            var wire = (int)(key & 7);
            switch (wire)
            {
                case 0:
                    result.Add((field, wire, ReadOnlyMemory<byte>.Empty, ReadVarint(message.Span, ref position)));
                    break;
                case 1:
                    position = Skip(message.Length, position, 8);
                    break;
                case 2:
                    var length = (int)ReadVarint(message.Span, ref position);
                    if (length < 0 || position + length > message.Length)
                    {
                        throw new InvalidDataException("a field is longer than its message");
                    }

                    result.Add((field, wire, message.Slice(position, length), 0));
                    position += length;
                    break;
                case 5:
                    position = Skip(message.Length, position, 4);
                    break;
                default:
                    throw new InvalidDataException($"unsupported wire type {wire}");
            }
        }

        return result;
    }

    static int Skip(int total, int position, int count) => position + count <= total ? position + count : throw new InvalidDataException("a field is longer than its message");

    static ulong ReadVarint(ReadOnlySpan<byte> bytes, ref int position)
    {
        ulong result = 0;
        var shift = 0;
        while (true)
        {
            if (position >= bytes.Length || shift > 63)
            {
                throw new InvalidDataException("a number is cut short");
            }

            var value = bytes[position++];
            result |= (ulong)(value & 0x7F) << shift;
            if ((value & 0x80) == 0)
            {
                return result;
            }

            shift += 7;
        }
    }
}
