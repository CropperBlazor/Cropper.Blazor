const { defineConfig, globalIgnores } = require('eslint/config');
const tsParser = require('@typescript-eslint/parser');
const tsPlugin = require('@typescript-eslint/eslint-plugin');
const prettierPlugin = require('eslint-plugin-prettier');

module.exports = defineConfig([
    globalIgnores(['**/node_modules/**', '**/coverage/**', '**/wwwroot/**']),

    {
        files: [
            'Cropper/**/*.{ts,tsx,mts,cts}',
            'test-utils/**/*.{ts,tsx,mts,cts}',
            'vitest.coverage.config.ts',
            'webpack.config.js',
        ],

        languageOptions: {
            parser: tsParser,
            parserOptions: {
                ecmaVersion: 'latest',
                sourceType: 'module',
            },
        },

        plugins: {
            '@typescript-eslint': tsPlugin,
            prettier: prettierPlugin,
        },

        rules: {
            // TypeScript & code quality rules
            '@typescript-eslint/no-unused-vars': [
                'error',
                { argsIgnorePattern: '^_' },
            ],
            '@typescript-eslint/no-explicit-any': 'error',
            '@typescript-eslint/consistent-type-imports': 'error',
            '@typescript-eslint/no-shadow': 'error',
            '@typescript-eslint/no-non-null-assertion': 'error',
            '@typescript-eslint/naming-convention': [
                'error',
                {
                    selector: 'default',
                    format: ['camelCase'],
                    leadingUnderscore: 'allow',
                },
                {
                    selector: 'import',
                    format: ['camelCase', 'PascalCase', 'UPPER_CASE'],
                },
                {
                    selector: 'variable',
                    format: ['camelCase', 'UPPER_CASE', 'PascalCase'],
                    leadingUnderscore: 'allow',
                },
                {
                    selector: 'parameter',
                    format: ['camelCase'],
                    leadingUnderscore: 'allow',
                },
                {
                    selector: 'typeLike',
                    format: ['PascalCase'],
                },
                {
                    selector: 'enumMember',
                    format: ['PascalCase', 'UPPER_CASE'],
                },
                {
                    selector: 'method',
                    format: ['camelCase'],
                    filter: {
                        regex: '^\\$',
                        match: false,
                    },
                },
                {
                    selector: [
                        'objectLiteralProperty',
                        'objectLiteralMethod',
                        'typeProperty',
                        'typeMethod',
                    ],
                    format: null,
                },
            ],
            complexity: ['error', 15],
            'max-depth': ['error', 4],
            eqeqeq: ['error', 'smart'],
            curly: ['error', 'all'],
            'no-unreachable': 'error',
            'no-constant-condition': ['error', { checkLoops: false }],
            'no-unused-expressions': 'error',
            'no-var': 'error',
            'prefer-const': 'error',
            'no-console': ['error', { allow: ['error', 'warn'] }],

            // Prettier integration
            'prettier/prettier': 'error',
        },
    },

    {
        files: [
            'Cropper/**/*.{ts,tsx,mts,cts}',
            'test-utils/**/*.{ts,tsx,mts,cts}',
        ],
        ignores: ['Cropper/**/*.d.ts'],
        languageOptions: {
            parser: tsParser,
            parserOptions: {
                projectService: true,
                tsconfigRootDir: __dirname,
            },
        },
        rules: {
            '@typescript-eslint/no-floating-promises': 'error',
            '@typescript-eslint/no-misused-promises': 'error',
            '@typescript-eslint/require-await': 'error',
        },
    },

    {
        files: ['Cropper/**/*.ts'],
        ignores: [
            'Cropper/**/*.d.ts',
            'Cropper/**/*.test.ts',
            'Cropper/**/*.spec.ts',
            'Cropper/cropperJsInterop.ts',
        ],
        rules: {
            'max-lines': [
                'warn',
                { max: 500, skipBlankLines: true, skipComments: true },
            ],
        },
    },

    {
        files: ['webpack.config.js'],
        rules: {
            'no-console': 'off',
        },
    },

    {
        files: ['Cropper/**/*.test.ts', 'Cropper/**/*.spec.ts', 'test-utils/**/*.ts'],
        rules: {
            '@typescript-eslint/no-explicit-any': 'off',
            '@typescript-eslint/no-non-null-assertion': 'off',
            '@typescript-eslint/no-floating-promises': 'off',
            '@typescript-eslint/no-misused-promises': 'off',
            '@typescript-eslint/require-await': 'off',
            complexity: 'off',
            'max-depth': 'off',
            'max-lines': 'off',
            'no-console': 'off',
        },
    },
]);
