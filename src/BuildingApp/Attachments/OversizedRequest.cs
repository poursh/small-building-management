using System.Text;
using BuildingApp.Security;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace BuildingApp.Attachments;

public static class OversizedRequest
{
    // Far more than the forms have; what is over it is left out.
    private const int Fields = 100;
    private const int FieldLength = 16 * 1024;

    /// <summary>
    /// A form of the manager with a file, too large for the server to read, is read here: the typed
    /// values are kept and the file is only measured. The page then refuses it as it does any file
    /// over the limit of a bill, in place of a server error.
    /// </summary>
    public static IApplicationBuilder UseOversizedBillAnswer(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var size = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
            var request = context.Request;
            // 30,000,000 bytes is the server's own limit, should there be none to ask.
            if (HttpMethods.IsPost(request.Method)
                && request.ContentLength > (size?.MaxRequestBodySize ?? 30_000_000)
                && context.User.IsInRole(RoleNames.Manager)
                && MediaTypeHeaderValue.TryParse(request.ContentType, out var type)
                && HeaderUtilities.RemoveQuotes(type.Boundary) is { Length: > 0 } boundary)
            {
                if (size is { IsReadOnly: false })
                {
                    size.MaxRequestBodySize = null;
                }

                context.Features.Set<IFormFeature>(new FormFeature(
                    await ReadAsync(new MultipartReader(boundary.Value!, request.Body), context.RequestAborted)));
            }

            await next(context);
        });

    private static async Task<IFormCollection> ReadAsync(MultipartReader reader, CancellationToken cancellation)
    {
        var fields = new Dictionary<string, StringValues>();
        var files = new FormFileCollection();
        var buffer = new byte[81920];
        while (await reader.ReadNextSectionAsync(cancellation) is { } section)
        {
            if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var part))
            {
                continue;
            }

            var name = HeaderUtilities.RemoveQuotes(part.Name).ToString();
            var isFile = part.IsFileDisposition();
            using var value = new MemoryStream();
            long length = 0;
            int read;
            while ((read = await section.Body.ReadAsync(buffer, cancellation)) > 0)
            {
                length += read;
                if (!isFile && length <= FieldLength)
                {
                    value.Write(buffer, 0, read);
                }
            }

            if (isFile)
            {
                var fileName = part.FileNameStar.HasValue ? part.FileNameStar : part.FileName;
                // Only its name and length: every page refuses it for the length, unread.
                files.Add(new FormFile(Stream.Null, 0, length, name,
                    HeaderUtilities.RemoveQuotes(fileName).ToString()));
            }
            else if (fields.Count < Fields)
            {
                fields[name] = StringValues.Concat(
                    fields.GetValueOrDefault(name), Encoding.UTF8.GetString(value.ToArray()));
            }
        }

        return new FormCollection(fields, files);
    }
}
