namespace MediaStorage.Api.Exceptions;
using System.Diagnostics;

[Serializable]
public class FfmpegCommandException(int exitCode, string errorMessage, ProcessStartInfo processStartInfo)
    : Exception($"Command ended with exit code {exitCode}: {errorMessage}")
{
    public int ExitCode { get; } = exitCode;

    public string ErrorMessage { get; } = errorMessage;

    public ProcessStartInfo ProcessStartInfo { get; } = processStartInfo;
}
