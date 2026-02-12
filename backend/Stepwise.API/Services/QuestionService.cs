using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;
using Stepwise.API.Entities;

namespace Stepwise.API.Services;

public class QuestionService : IQuestionService
{
    private readonly StepwiseDbContext _context;

    public QuestionService(StepwiseDbContext context)
    {
        _context = context;
    }

    public async Task<Question> CreateDirectQuestionAsync(
        Guid sessionId, int slideNumber, float x, float y,
        string content, int contributorCount)
    {
        var question = new Question
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            SlideNumber = slideNumber,
            Content = content,
            ContributorCount = contributorCount,
            CreatedAt = DateTime.UtcNow,
            X = x,
            Y = y
        };

        _context.Questions.Add(question);
        await _context.SaveChangesAsync();

        return question;
    }

    public async Task<(Pin Pin, Question Question)> CreateCustomQuestionAsync(
        Guid sessionId, Guid userId, int slideNumber, float x, float y, string content)
    {
        await EnsureSessionAndUserExist(sessionId, userId);

        var pin = new Pin
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            UserId = userId,
            SlideNumber = slideNumber,
            X = x,
            Y = y,
            Type = PinType.Custom,
            CustomContent = content,
            CreatedAt = DateTime.UtcNow
        };

        _context.Pins.Add(pin);

        var question = new Question
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            SlideNumber = slideNumber,
            Content = content,
            ContributorCount = 1,
            CreatedAt = DateTime.UtcNow,
            X = x,
            Y = y
        };

        _context.Questions.Add(question);
        await _context.SaveChangesAsync();

        return (pin, question);
    }

    public async Task<Question?> GetQuestionAsync(Guid questionId)
    {
        return await _context.Questions.FindAsync(questionId);
    }

    public async Task<bool> JoinQuestionAsync(Guid questionId)
    {
        var question = await _context.Questions.FindAsync(questionId);
        if (question == null) return false;

        question.ContributorCount++;
        await _context.SaveChangesAsync();
        return true;
    }

    private async Task EnsureSessionAndUserExist(Guid sessionId, Guid userId)
    {
        var session = await _context.Sessions.FindAsync(sessionId);
        if (session == null)
        {
            session = new Session
            {
                Id = sessionId,
                Title = "Auto-created Session",
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };
            _context.Sessions.Add(session);
        }

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            user = new User
            {
                Id = userId,
                CreatedAt = DateTime.UtcNow,
                LastActiveAt = DateTime.UtcNow
            };
            _context.Users.Add(user);
        }
    }
}
