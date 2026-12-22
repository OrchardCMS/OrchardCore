using Microsoft.AspNetCore.Mvc;
using OrchardCore.Demo.Models;
using OrchardCore.Demo.ViewModels;
using OrchardCore.DisplayManagement;
using YesSql;

namespace OrchardCore.Demo.Controllers;

public sealed class TodoController : Controller
{
    private readonly ISession _session;
    private readonly Entities.IIdGenerator _idGenerator;

    public TodoController(ISession session, Entities.IIdGenerator idGenerator)
    {
        _session = session;
        _idGenerator = idGenerator;
    }

    public async Task<IActionResult> Index()
    {
        var list = (await _session.Query<TodoModel>().ListAsync())
            .Select(m => new Shape("Todo", CreateViewModel(m)))
            .ToList();

        return View(list);
    }

    public IActionResult Create()
    {
        return EditView(new TodoViewModel { TodoId = _idGenerator.GenerateUniqueId() });
    }

    public async Task<IActionResult> Edit(string todoId)
    {
        var model = (await _session.Query<TodoModel>().ListAsync())
            .FirstOrDefault(m => m.TodoId == todoId);

        if (model == null)
        {
            return NotFound();
        }

        return EditView(CreateViewModel(model));
    }

    [HttpPost]
    public async Task<IActionResult> Update(TodoViewModel viewModel, string returnUrl = "")
    {
        if (ModelState.IsValid)
        {
            var model = (await _session.Query<TodoModel>().ListAsync())
                .FirstOrDefault(m => m.TodoId == viewModel.TodoId);

            model ??= new TodoModel() { TodoId = viewModel.TodoId };

            model.Text = viewModel.Text;
            model.DueDate = viewModel.DueDate;
            model.IsCompleted = viewModel.IsCompleted;

            await _session.SaveAsync(model);

            if (Url.IsLocalUrl(returnUrl))
            {
                return this.Redirect(returnUrl, true);
            }

            return RedirectToAction(nameof(Index), "Todo");
        }

        return EditView(viewModel);
    }

    public async Task<IActionResult> Delete(string todoId)
    {
        var model = (await _session.Query<TodoModel>().ListAsync())
            .FirstOrDefault(m => m.TodoId == todoId);

        if (model == null)
        {
            return NotFound();
        }

        _session.Delete(model);

        return RedirectToAction(nameof(Index), "Todo");
    }

    private ViewResult EditView(TodoViewModel viewModel)
        => View(nameof(Edit), new Shape("Todo_Edit", viewModel));

    private static TodoViewModel CreateViewModel(TodoModel model)
        => new()
        {
            TodoId = model.TodoId,
            Text = model.Text,
            DueDate = model.DueDate,
            IsCompleted = model.IsCompleted,
        };
}
