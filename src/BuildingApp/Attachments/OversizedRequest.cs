using System.Text;
using BuildingApp.Security;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace BuildingApp.Attachments;

public static class OversizedRequest
{
    // The most that is read at all, far more than a photograph or a scan of a bill.
    private const long LargestBody = 100 * 1024 * 1024;

    // Far more than any form has; a body with more is no form of this application.
    private const int Parts = 100;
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
            // 30,000,000 bytes is the server's own limit, should there be none to ask. The status
            // page of a refusal runs through here again, when the body has been read.
            if (!HttpMethods.IsPost(request.Method)
                || !(request.ContentLength > (size?.MaxRequestBodySize ?? 30_000_000))
                || !context.User.IsInRole(RoleNames.Manager)
                || context.Features.Get<IStatusCodeReExecuteFeature>() is not null
                || !MediaTypeHeaderValue.TryParse(request.ContentType, out var type)
                || !type.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
            {
                await next(context);
                return;
            }

            if (request.ContentLength > LargestBody)
            {
                Refuse(context, StatusCodes.Status413PayloadTooLarge);
                return;
            }

            if (size is { IsReadOnly: false })
            {
                size.MaxRequestBodySize = LargestBody;
            }

            var form = await TryReadAsync(
                HeaderUtilities.RemoveQuotes(type.Boundary).ToString(), request.Body, context.RequestAborted);
            if (form is null)
            {
                Refuse(context, StatusCodes.Status400BadRequest);
                return;
            }

            context.Features.Set<IFormFeature>(new FormFeature(form));
            await next(context);
        });

    // Answered by the status page, which is drawn for a request that only asks.
    private static void Refuse(HttpContext context, int status)
    {
        context.Request.Method = HttpMethods.Get;
        context.Response.StatusCode = status;
    }

    /// <summary>The form of a body; null when the body is cut off or is no such form.</summary>
    private static async Task<IFormCollection?> TryReadAsync(
        string boundary, Stream body, CancellationToken cancellation)
    {
        try
        {
            // The longest boundary the server accepts in any form.
            if (boundary.Length is > 0 and <= 128)
            {
                try
                {
                    return await ReadAsync(new MultipartReader(boundary, body), cancellation);
                }
                catch (InvalidDataException)
                {
                }
            }

            // Read to the end: a browser still sending does not show an answer.
            await body.CopyToAsync(Stream.Null, cancellation);
        }
        catch (IOException)
        {
        }

        return null;
    }

    private static async Task<IFormCollection> ReadAsync(MultipartReader reader, CancellationToken cancellation)
    {
        var fields = new Dictionary<string, StringValues>();
        var files = new FormFileCollection();
        var buffer = new byte[81920];
        var parts = 0;
        while (await reader.ReadNextSectionAsync(cancellation) is { } section)
        {
            if (++parts > Parts)
            {
                throw new InvalidDataException("Too many parts.");
            }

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
            else
            {
                fields[name] = StringValues.Concat(
                    fields.GetValueOrDefault(name), Encoding.UTF8.GetString(value.ToArray()));
            }
        }

        return new FormCollection(fields, files);
    }
}
