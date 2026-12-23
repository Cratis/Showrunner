// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#if DEBUG
using System.Text;

namespace Cratis.Showrunner.WatchdogJob.ImageRetention.for_Protobuf;

public class when_speaking_to_the_runtime : Specification
{
    /// <summary>
    /// A ListImagesResponse with one Image (id, one tag, one digest, a size of 300 that takes two bytes, and a field the job does not know that must be skipped), written byte by byte as containerd sends it.
    /// </summary>
    /// <returns>The message.</returns>
    static byte[] ListImagesResponse()
    {
        static byte[] Text(int field, string value) => [(byte)((field << 3) | 2), (byte)value.Length, .. Encoding.UTF8.GetBytes(value)];
        byte[] image = [.. Text(1, "sha256:aa"), .. Text(2, "ghcr.io/x/y:1"), .. Text(3, "ghcr.io/x/y@sha256:bb"), 0x20, 0xAC, 0x02, 0x28, 0x07];
        return [0x0A, (byte)image.Length, .. image];
    }

    static byte[] ExpectedRequest() => [0x0A, 0x0B, 0x0A, 0x09, .. Encoding.UTF8.GetBytes("sha256:aa")];

    IReadOnlyList<NodeImage> _images = default!;
    byte[] _request = default!;
    byte[] _framed = default!;
    Exception? _compressed;

    void Because()
    {
        _images = Protobuf.ListImagesResponse(Protobuf.Unframe(Protobuf.Frame(ListImagesResponse())));
        _request = Protobuf.RemoveImageRequest("sha256:aa");
        _framed = Protobuf.Frame(_request);
        _compressed = Catch.Exception(() => Protobuf.Unframe(new byte[] { 1, 0, 0, 0, 0 }));
    }

    [Fact] void should_read_the_id() => _images[0].Id.ShouldEqual("sha256:aa");
    [Fact] void should_read_the_tags() => _images[0].Tags.ShouldEqualInOrder(["ghcr.io/x/y:1"]);
    [Fact] void should_read_the_digests() => _images[0].Digests.ShouldEqualInOrder(["ghcr.io/x/y@sha256:bb"]);
    [Fact] void should_read_a_size_of_more_than_one_byte() => _images[0].SizeBytes.ShouldEqual(300);
    [Fact] void should_write_the_image_in_the_spec_of_the_request() => _request.ShouldEqualInOrder(ExpectedRequest());
    [Fact] void should_frame_a_message_with_its_length() => _framed.Take(5).ToArray().ShouldEqualInOrder(new byte[] { 0, 0, 0, 0, (byte)_request.Length });
    [Fact] void should_refuse_a_compressed_frame() => _compressed.ShouldBeOfExactType<InvalidDataException>();
}
#endif
