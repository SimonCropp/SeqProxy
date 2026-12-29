static class SeqUrl
{
    // MVC routing ignores a single trailing slash. So match that here, otherwise a url could skip
    // the middleware, and its authorization, but still reach a BaseSeqController.
    public static bool IsSeqUrl(this HttpContext context)
    {
        var path = context.Request.Path;
        return path == "/api/events/raw" ||
               path == "/api/events/raw/" ||
               path == "/seq" ||
               path == "/seq/";
    }
}