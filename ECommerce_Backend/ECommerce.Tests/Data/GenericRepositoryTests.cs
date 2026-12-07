using ECommerce.Api.Models;
using ECommerce.Api.Repositories;
using ECommerce.Tests.Helpers;

namespace ECommerce.Tests.Data;

public class GenericRepositoryTests
{
    [Fact]
    public async Task RepositorySupportsInsertReadUpdateExistenceAndDelete()
    {
        await using var database = await TestDatabaseFactory.CreateAsync();
        await using var context = database.CreateContext();
        var repository = new GenericRepository<Category>(context);
        var category = new Category { CategoryName = "Books" };

        await repository.AddAsync(category);
        await repository.SaveChangesAsync();

        Assert.True(category.CategoryId > 0);
        Assert.True(await repository.ExistsAsync(item => item.CategoryName == "Books"));
        Assert.Equal(category.CategoryId, (await repository.GetByIdAsync(category.CategoryId))!.CategoryId);
        Assert.Single(await repository.GetAllAsync());

        category.CategoryName = "Music";
        repository.Update(category);
        await repository.SaveChangesAsync();

        Assert.Equal("Music", (await repository.GetByIdAsync(category.CategoryId))!.CategoryName);

        repository.Delete(category);
        await repository.SaveChangesAsync();

        Assert.Empty(await repository.GetAllAsync());
        Assert.False(await repository.ExistsAsync(item => item.CategoryId == category.CategoryId));
    }
}
