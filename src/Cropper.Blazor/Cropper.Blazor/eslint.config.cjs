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
            complexity: ['error', 15],
            'max-depth': ['error', 4],
            eqeqeq: ['error', 'smart'],
            'no-var': 'error',
            'prefer-const': 'error',
            'no-console': ['error', { allow: ['error', 'warn'] }],

            // Prettier integration
            'prettier/prettier': 'error',
        },
    },

    {
        files: ['webpack.config.js'],
        rules: {
            'no-console': 'off',
        },
    },

    {
        files: ['Cropper/**/*.test.ts', 'Cropper/**/*.spec.ts'],
        rules: {
            '@typescript-eslint/no-explicit-any': 'off',
            complexity: 'off',
            'max-depth': 'off',
            'no-console': 'off',
        },
    },
]);
